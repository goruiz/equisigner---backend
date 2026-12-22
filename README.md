# Equisigner - Backend

API REST de **Equisigner** (firma electrónica de documentos): solicitudes de firma individuales, maestras y masivas,
integración con el proveedor de firma Eclisoft, notificaciones por correo, redirecciones/webhooks hacia sistemas satélite,
y carga masiva de firmas desde Excel.

- **Plataforma:** .NET 10 (`net10.0`), ASP.NET Core Minimal APIs, EF Core 10 (SQL Server), Hangfire, FluentValidation.
- **Arquitectura:** Vertical Slice (un caso de uso = una carpeta con Manejador, PuntoEntrada, DTO y Validador). Ver [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md).
- **Módulos:** **Firmas**, **Firma Masiva**, **Varios** (HTML a PDF) y **Gestión** (usuarios con permiso, grupos y fachada `/Gestion/*` que consume el frontend). Ver [`docs/GESTION.md`](docs/GESTION.md).
- **Estado vivo del proyecto:** [`docs/ESTADO_PROYECTO.md`](docs/ESTADO_PROYECTO.md) (leer primero).
- **Seguridad:** por decisión del proyecto, la API **no tiene autenticación por ahora**. Ver [`docs/DECISIONES.md`](docs/DECISIONES.md) (D-03). No exponerla a redes no confiables hasta habilitarla.

## Estructura

```
Equisigner.slnx
src/Equisigner.Api/          API (Program.cs, Core, Infrastructure, Features)
tests/Equisigner.Tests/      Pruebas xUnit (unitarias + integración con WebApplicationFactory)
docs/                        Documentación (arquitectura, dependencias externas, funcionalidades, decisiones, notas de módulo)
.config/dotnet-tools.json    Herramienta local dotnet-ef
```

## Requisitos

- SDK de .NET 10 (`dotnet --version` >= 10.0.100).
- SQL Server (LocalDB, contenedor o instancia remota) para ejecutar contra una base real. **No es necesario** para compilar, probar ni para que la API arranque en `Development`.
- Opcional: [Gotenberg](https://gotenberg.dev) (`docker run -p 3000:3000 gotenberg/gotenberg:8`) para la conversión HTML a PDF.

## Configuración

La configuración sigue el orden estándar de .NET: `appsettings.json` < `appsettings.{Entorno}.json` < user-secrets (solo Development) < variables de entorno.
Los archivos versionados contienen **solo placeholders/valores no secretos**. Nunca guarde cadenas de conexión con credenciales, tokens ni
contraseñas en el repositorio.

Desarrollo local con user-secrets:

```powershell
cd src/Equisigner.Api
dotnet user-secrets set "ConnectionStrings:WebApiDatabase" "Server=localhost;Database=Equisigner;User Id=...;Password=...;TrustServerCertificate=True"
```

En QA/producción use variables de entorno con doble guion bajo (`ConnectionStrings__WebApiDatabase`, `AlmacenDocumentos__RutaRaiz`, ...)
o el gestor de secretos de su plataforma. El listado completo de claves está en [`docs/DEPENDENCIAS_EXTERNAS.md`](docs/DEPENDENCIAS_EXTERNAS.md).

Claves obligatorias al arrancar (validadas con *fail-fast*): `AlmacenDocumentos:RutaRaiz` y `Gotenberg:Url`. En `Development` ya vienen con valores locales,
y Hangfire usa almacenamiento en memoria, por lo que la API arranca sin ningún servicio externo.

## Ejecutar

```powershell
dotnet run --project src/Equisigner.Api --launch-profile http     # http://localhost:5264, abre /swagger
```

### Desarrollo con el frontend (`/Gestion`)

El frontend (`equisigner---frontend`) apunta a `https://localhost:7164/Gestion`. El perfil `https` de `launchSettings.json` publica `https://localhost:7164` y
`http://localhost:5264`; CORS permite `http://localhost:4200` en Development (`Cors:OrigenesPermitidos` en `appsettings.Development.json`).

```powershell
dotnet dev-certs https --trust                                        # una vez, para el certificado de desarrollo
dotnet run --project src/Equisigner.Api --launch-profile https
```

En `Development`, al arrancar la API aplica las migraciones a `ConnectionStrings:WebApiDatabase` (por defecto SQL Server LocalDB `(localdb)\MSSQLLocalDB`, base `Equisigner`)
y siembra datos de ejemplo de forma idempotente (sección `Desarrollo`): el usuario administrador **`admin@equisigner.example`** (el que usa el frontend por defecto), catálogos
base (estados y tipos) y 12 solicitudes de ejemplo con un PDF cada una. Para usar otra base: `dotnet user-secrets set "ConnectionStrings:WebApiDatabase" "..."`. Esto solo ocurre en Development;
en otros entornos `Desarrollo:AplicarMigraciones` y `Desarrollo:Sembrar` son `false`. Si la base no está disponible, la API lo registra y arranca igualmente (sin datos). Detalle en [`docs/GESTION.md`](docs/GESTION.md).

- Swagger UI: `/swagger` (se desactiva con `Swagger:Habilitado=false`).
- Salud: `GET /health`.
- Las credenciales de integraciones externas (Eclisoft, gestor documental, correo SMTP, colas, CRM...) **no** están en appsettings: se administran en la tabla
  `Equisigner.CatalogoCredencial` vía `/api/equisigner/catalogo-credencial`.

## Contrato HTTP

- Los endpoints de `/api/equisigner/*` devuelven el DTO directamente (sin sobre). Todos los identificadores de catálogo (`estadoId`, `tipoId`, `entidadId`, `subEntidadId`, `aplicacionId`) son `Guid`.
- Los errores de validación o de negocio salen como `{ "mensaje": "...", "errores": [...]? }` con HTTP 400 (validación/regla de negocio), 404 (no existe) o 503 (firma en curso); lo traduce `ManejadorErroresMiddleware`.
- La fachada `/Gestion/*` conserva la envoltura `{ datos, codigo, mensaje }` que consume el frontend (ver [`docs/GESTION.md`](docs/GESTION.md)).
- Los catálogos `Estado`, `Tipo` y `Entidad` se referencian en el código por su `Codigo` estable (`CodigosCatalogo`), no por números ni por `Guid`.

## Pruebas

```powershell
dotnet test            # no requieren SQL Server ni servicios externos (EF Core InMemory)
```

## Migraciones de base de datos (EF Core)

Migraciones (en `src/Equisigner.Api/Infrastructure/Persistence/Migrations`):

| Migración | Contenido |
|---|---|
| `Inicial` | Esquema `Equisigner` completo: 25 tablas con sus claves, índices y relaciones. Solo siembra los datos imprescindibles: los 12 estados y 2 tipos de solicitud (con id fijo) y los 2 permisos de visualización. El resto de tablas nace vacío. |

```powershell
dotnet tool restore
# aplicar a la base configurada en ConnectionStrings:WebApiDatabase
dotnet ef database update --project src/Equisigner.Api
# crear una migración nueva
dotnet ef migrations add NombreMigracion --project src/Equisigner.Api --output-dir Infrastructure/Persistence/Migrations
# script SQL idempotente para DBA
dotnet ef migrations script --idempotent --project src/Equisigner.Api -o equisigner.sql
```

La fábrica de tiempo de diseño toma la cadena de `ConnectionStrings:WebApiDatabase` o de la variable `EQUISIGNER_DESIGN_CONNECTION`.
Decisiones de esquema en [`docs/DECISIONES.md`](docs/DECISIONES.md) (D-06).

## Documentación

| Documento | Contenido |
|---|---|
| [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md) | Estructura, capas, pipeline, convenciones, módulo Gestión y cómo añadir un módulo. |
| [`docs/GESTION.md`](docs/GESTION.md) | Módulo Gestión: esquema de tablas, endpoints `/Gestion/*` ↔ casos de uso, datos de desarrollo y suposiciones. |
| [`docs/DEPENDENCIAS_EXTERNAS.md`](docs/DEPENDENCIAS_EXTERNAS.md) | Sistemas externos y variables de configuración de cada uno. |
| [`docs/PRUEBA_FIRMA_LOCAL.md`](docs/PRUEBA_FIRMA_LOCAL.md) | Probar de punta a punta la firma y el correo en local (simulador de Eclisoft, SMTP, endpoints públicos `firma-publica`). |
| [`docs/FUNCIONALIDADES.md`](docs/FUNCIONALIDADES.md) | Endpoints de la API y casos de uso por módulo. |
| [`docs/DECISIONES.md`](docs/DECISIONES.md) | Decisiones de diseño, desviaciones y limitaciones/pendientes. |
| [`docs/modulos/`](docs/modulos) | Notas funcionales detalladas por módulo. |
