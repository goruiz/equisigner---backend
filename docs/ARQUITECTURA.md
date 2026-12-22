# Arquitectura

## Visión general

API monolítica modular sobre ASP.NET Core Minimal APIs con **Vertical Slice Architecture**: cada caso de uso vive en su propia carpeta
y contiene todo lo que necesita (punto de entrada HTTP, manejador con la lógica, DTO de entrada/salida y validador FluentValidation).
No se usa MediatR ni controladores; los manejadores se inyectan directamente en el endpoint.

```
Cliente HTTP ──► ManejadorErroresMiddleware ──► CORS ──► Swagger ──► Endpoint (PuntoEntrada)
                                                                          │
                                                       Manejador (caso de uso) ◄── Validador (FluentValidation)
                                                                          │
                              IFabricaContextoBaseDatos ──► BddEquisignerContext ──► SQL Server (esquema "Equisigner")
                                                                          │
                       Clientes de integración (Eclisoft, gestor documental, CRM, microservicio de clientes, Service Bus, SMTP, Gotenberg, webhook)
                                                                          │
                              Hangfire (cola "firma_masiva") ──► ProcesarLoteFirmaMasivaTrabajo
```

## Estructura del proyecto `src/Equisigner.Api`

| Carpeta | Contenido |
|---|---|
| `Program.cs` | Composición mínima: servicios, pipeline, endpoints. |
| `Core/` | Elementos transversales sin dependencias de infraestructura: `Dominio` (`IAuditable`, `ISoftDelete`), `Excepciones` (`ReglaNegocioException`, `ValidacionAppException`, `NotFoundAppException`, `FirmaEnCursoException`), `Middleware` (manejo centralizado de errores), `Seguridad` (`IUsuarioActual`), `Utilitarios` (`FechaEcuador`, `TextoUtil`, `CodigosCatalogo`, `ConstantesNegocio`, paginación), `Hosting` (registro de servicios API y mapeo de endpoints), `Opciones` (opciones tipadas de CORS, Swagger, Gotenberg, límites, Hangfire). |
| `Infrastructure/` | `Persistence` (`BddEquisignerContext`, `IFabricaContextoBaseDatos`/`FabricaContextoBaseDatos`, `CatalogosExtensiones`, fábrica de diseño, `Migrations`, `Desarrollo` con el sembrado), `AlmacenDocumentos` (almacén en carpeta compartida), `InfrastructureModule` (DI de persistencia, almacén, Gotenberg, Hangfire, validadores). |
| `Features/Firmas/` | Módulo Firmas: `Aplicacion`, `CatalogoCredenciales`, `Certificado`, `Cliente`, `Entidad`, `Estado`, `Tipo`, `Solicitud` (+ Documento, Eclisoft, FirmarSolicitud, PreFirmar, Reintento, Reproceso, WebhookConfirmacionFirma...), `SolicitudDetalle`, `Notificaciones`, `Redireccion`, `UsuarioPortal`. Registro: `FirmasModule` (`AddFirmas`, `MapFirmas`). |
| `Features/FirmaMasiva/` | Módulo Firma Masiva: `CargaEnvio` (plantilla, entrada, validación de Excel), `Configuracion`, `EntidadFirma`, `Envios` (confirmar, lotes, procesamiento Hangfire, salida). Registro: `FirmaMasivaModule`. |
| `Features/Varios/` | Utilidades: conversión HTML a PDF. Registro: `VariosModule`. |
| `Features/Gestion/` | Módulo Gestión: usuarios con permiso de visualización, grupos y asignaciones, consulta de solicitudes por grupos y fachada `/Gestion/*` (ver `GESTION.md`). Registro: `GestionModule`. |

Anatomía de un caso de uso (`Features/<Modulo>/<Entidad>/<Caso>/`):

```
<Caso>Manejador.cs        lógica de negocio (se registra solo, por convención "*Manejador")
<Caso>PuntoEntrada.cs     Map<Caso>PuntoEntrada(this RouteGroupBuilder): verbo, ruta, metadatos OpenAPI
<Caso>SolicitudDto.cs     entrada
<Caso>RespuestaDto.cs     salida
<Caso>Validador.cs        reglas FluentValidation (se registran todas por ensamblado)
```

Las entidades EF (`*Entidad.cs`) viven junto a la carpeta de su agregado
dentro de cada módulo (ver D-02 en `DECISIONES.md`); el contexto EF las compone en `Infrastructure/Persistence`.

## Pipeline HTTP

1. `ManejadorErroresMiddleware` (primero): traduce excepciones a `{ "mensaje": ..., "errores": [...] }`.
   | Excepción | HTTP |
   |---|---|
   | `ValidacionAppException` / `ReglaNegocioException` | 400 |
   | `NotFoundAppException` / `KeyNotFoundException` | 404 |
   | `FirmaEnCursoException` | 503 |
   | cualquier otra | 500 con mensaje genérico (el detalle solo se registra en logs) |
2. CORS según `Cors:OrigenesPermitidos` (si está vacío no se habilita ningún origen cruzado).
3. Swagger/OpenAPI en `/swagger` (`Swagger:Habilitado`).
4. Endpoints de Firmas/Firma Masiva/Varios bajo el grupo raíz `/api`, la fachada `/Gestion/*` (sin `/api`) y `GET /health`.

Los endpoints nativos devuelven el DTO directamente (p. ej. `POST solicitud` responde 201 con la solicitud creada) y los errores salen siempre por el middleware, con su código HTTP real. La única excepción es la fachada `/Gestion/*`, que mantiene la envoltura `{ datos, codigo, mensaje }` que consume el frontend.

## Persistencia

- Un único `BddEquisignerContext` con esquema por defecto `Equisigner`. Todos los manejadores obtienen el contexto desde `IFabricaContextoBaseDatos`
  (`await using var db = await fabrica.CrearDbContextEquisignerAsync()`), lo que permite contextos de vida corta (también en Hangfire) y sustituirlos en pruebas.
- Auditoría (`IAuditable`: `FechaCreacion`, `CreadoPor`...) y borrado lógico (`ISoftDelete`: `EsEliminado`...). `CreadoPor` se toma de `IUsuarioActual`
  (hoy `Guid.Empty` porque no hay autenticación).
- Catálogos con código estable: `Estado`, `Tipo` y `Entidad` tienen una columna `Codigo` única que el negocio referencia mediante `CodigosCatalogo` (p. ej. `CodigosCatalogo.Estados.Firmado`). `CatalogosExtensiones.ObtenerEstadoIdAsync` / `ObtenerTipoIdAsync` resuelven código a `Guid` y lanzan `NotFoundAppException` si falta. `Entidad` y `Aplicacion` tienen además `CodigoIntegracion` (numérico), el identificador con el que los sistemas externos (CRM) los conocen.
- El contenido binario de los documentos vive solo en el almacén (`AlmacenDocumentos`); la tabla `Documento` guarda la ruta, el tamaño y el hash.
- `Nullable` está deshabilitado a propósito (ver D-05): el esquema (NULL/NOT NULL) del modelo EF depende de ello.

## Procesos en segundo plano

Hangfire (almacenamiento SQL Server en producción, memoria en desarrollo) ejecuta `ProcesarLoteFirmaMasivaTrabajo` en la cola `firma_masiva`
(`[AutomaticRetry(Attempts = 0)]`). El servidor escucha `firma_masiva` y `default` (`Hangfire:Colas`). El consumidor de la cola de Azure Service Bus
de `pre-firmar` es un worker **externo** a esta API (fuera de alcance).

## Módulo Gestión y fachada `/Gestion/*`

`Features/Gestion` (ver [`GESTION.md`](GESTION.md)) aporta el dominio propio del portal interno: `UsuarioEntidad`, `PermisoVisualizacion`, `Grupo`,
`GrupoEntidad` y `GrupoUsuarioEntidad` (entidades EF registradas en `BddEquisignerContext`), reutilizando `EntidadFirmaEntidad` de Firmas.
Sus casos de uso siguen la anatomía vertical (manejador + DTO + validador) pero **sin `PuntoEntrada`**: la única superficie HTTP es la fachada
`GestionFachada` (`MapGestion`), montada en `/Gestion` —**fuera** del grupo `/api`— porque el frontend la consume sin ese prefijo. La fachada solo enlaza
la petición, invoca un manejador y mapea la respuesta con `Mapeadores` a los DTO del contrato (`ContratoDtos`), serializados con `RespuestasGestion`
(camelCase, nulos explícitos, envoltura `{ datos, codigo, mensaje }`). Los manejadores de Firmas que reutiliza (`BuscarSolicitudesManejador`,
`BuscarSolicitudUnicaSinDocumentoManejador`, `ObtenerTodosEstados/EntidadesManejador`, `ObtenerDocumentosPorSolicitudManejador`, `DescargarDocumentoManejador`)
no conocen la fachada.

En `Development`, `SembradoDesarrollo` aplica migraciones y siembra datos de ejemplo (sección `Desarrollo`; desactivado en `appsettings.json`).

## Cómo añadir un módulo

1. Crear `Features/<Modulo>/` con la anatomía de arriba (un caso de uso por carpeta).
2. Añadir entidades (`ISoftDelete`/`IAuditable`) y sus `DbSet`/configuración en `Infrastructure/Persistence/BddEquisignerContext.cs`.
3. Crear `<Modulo>Module` con `Add<Modulo>(this IServiceCollection, IConfiguration)` y `Map<Modulo>(...)` (`GestionModule` es un ejemplo mínimo).
4. Registrar en `Program.cs` (`builder.Services.AddGestion(builder.Configuration);`) y en `Core/Hosting/EndpointsExtension.cs` (`api.MapFirmas();` para rutas bajo `/api`,
   o `app.MapGestion();` si el módulo debe colgar de otro prefijo).
5. Generar migración: `dotnet ef migrations add <Nombre> --project src/Equisigner.Api --output-dir Infrastructure/Persistence/Migrations` y revisar el SQL con
   `dotnet ef migrations script <Anterior> <Nueva> --project src/Equisigner.Api`.
6. Los manejadores se registran solos si terminan en `Manejador`; los validadores, si implementan `AbstractValidator<T>`.
7. Reutilizar `CodigosCatalogo`, `ConstantesNegocio`, `CatalogosExtensiones`, `IUsuarioActual`, `ValidacionAppException`/`NotFoundAppException`/`ReglaNegocioException`, `ResultadoPaginado` y las pruebas base de
   `tests/Equisigner.Tests/Infra`.

## Habilitar autenticación en el futuro

`Program.cs` y `EndpointsExtension` dejan el punto de extensión: `app.UseAuthentication(); app.UseAuthorization();` y `RequireAuthorization()` sobre el grupo `/api` y sobre el grupo `/Gestion` (`GestionFachada.MapGestionFachada`)
(se hereda a todas las rutas; usar `.AllowAnonymous()` en `/health`). `IUsuarioActual` ya lee los claims `id`/`sub`/`nameidentifier` y `email`.
Se recomienda JWT Bearer con `NameClaimType = "id"` y `MapInboundClaims = false`.

## Pruebas

`tests/Equisigner.Tests` (xUnit): pruebas de contrato de los endpoints de solicitud (crear, rechazar, último estado) y de la validación de cruce de Excel,
unitarias (middleware, paginación, opciones, `IUsuarioActual`) e integración con `WebApplicationFactory<Program>` sobre EF Core InMemory
(`Infra/EquisignerApiFactory`): catálogos, búsqueda de solicitudes con filtros, listado paginado de lotes, errores, Swagger, rutas y CORS. `tests/Equisigner.Tests/Gestion` cubre Gestión: validadores y reglas (`GestionReglasPruebas`), todos los endpoints `/Gestion/*` con verificación de método, ruta, envoltura y forma JSON (`GestionFachadaApiPruebas`) y un test de contrato que comprueba los 25 endpoints de `CONTRATO_API.md` del frontend (`ContratoGestionPruebas`).
InMemory no valida índices filtrados, restricciones CHECK ni SQL específico de SQL Server.
