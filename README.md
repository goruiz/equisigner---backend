# Equisigner - Backend

API REST de **Equisigner** (firma electrónica de documentos): solicitudes de firma individuales, maestras y masivas,
integración con el proveedor de firma Eclisoft, notificaciones por correo, redirecciones/webhooks hacia sistemas satélite,
carga masiva de firmas desde Excel y motor ETL de migración desde la base de datos legacy.

- **Plataforma:** .NET 11 (`net11.0`), ASP.NET Core Minimal APIs, EF Core 11 (SQL Server), Hangfire, FluentValidation.
- **Arquitectura:** Vertical Slice (un caso de uso = una carpeta con Manejador, PuntoEntrada, DTO y Validador). Ver [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md).
- **Estado:** Fases A (módulos **Firmas** y **Firma Masiva**) y B (módulo **Gestión**: usuarios con permiso, grupos y fachada `/Gestion/*` que consume el frontend) completas. Ver [`docs/GESTION.md`](docs/GESTION.md).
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

- SDK de .NET 11 (`dotnet --version` >= 11.0.100).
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
dotnet user-secrets set "ConnectionStrings:EquisignerLegacyDatabase" "..."      # solo si usará el ETL
dotnet user-secrets set "EtlMigracionEquisigner:TokenSeguridad" "<guid-secreto>"  # solo si usará el ETL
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

El frontend (`equisigner - Frontend`) apunta a `https://localhost:7164/Gestion`. El perfil `https` de `launchSettings.json` publica `https://localhost:7164` y
`http://localhost:5264`; CORS permite `http://localhost:4200` en Development (`Cors:OrigenesPermitidos` en `appsettings.Development.json`).

```powershell
dotnet dev-certs https --trust                                        # una vez, para el certificado de desarrollo
dotnet run --project src/Equisigner.Api --launch-profile https
```

En `Development`, al arrancar la API aplica las migraciones a `ConnectionStrings:WebApiDatabase` (por defecto SQL Server LocalDB `(localdb)\MSSQLLocalDB`, base `Equisigner`)
y siembra datos de ejemplo de forma idempotente (sección `Desarrollo`): el usuario administrador **`admin@equisigner.example`** (el que usa el frontend por defecto), catálogos
mínimos y 12 solicitudes de ejemplo con un PDF cada una. Para usar otra base: `dotnet user-secrets set "ConnectionStrings:WebApiDatabase" "..."`. Esto solo ocurre en Development;
en otros entornos `Desarrollo:AplicarMigraciones` y `Desarrollo:Sembrar` son `false`. Si la base no está disponible, la API lo registra y arranca igualmente (sin datos). Detalle en [`docs/GESTION.md`](docs/GESTION.md).

- Swagger UI: `/swagger` (se desactiva con `Swagger:Habilitado=false`).
- Salud: `GET /health`.
- Las credenciales de integraciones externas (Eclisoft, gestor documental, correo SMTP, colas, CRM...) **no** están en appsettings: se administran en la tabla
  `Equisigner.CatalogoCredencial` vía `/api/equisigner/catalogo-credencial`.

## Pruebas

```powershell
dotnet test            # 109 pruebas; no requieren SQL Server ni servicios externos (EF Core InMemory)
```

## Migraciones de base de datos (EF Core)

Migraciones: `InicialEquisigner` (esquema `Equisigner` completo, 20 tablas) y `AgregarModuloGestion` (5 tablas del módulo Gestión + siembra del catálogo de permisos).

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
Para bases ya existentes (migradas con el historial antiguo) vea [`docs/DECISIONES.md`](docs/DECISIONES.md) (D-06).

## Documentación

| Documento | Contenido |
|---|---|
| [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md) | Estructura, capas, pipeline, convenciones, módulo Gestión y cómo añadir un módulo. |
| [`docs/GESTION.md`](docs/GESTION.md) | Módulo Gestión: esquema de tablas, endpoints `/Gestion/*` ↔ casos de uso, datos de desarrollo y suposiciones. |
| [`docs/DEPENDENCIAS_EXTERNAS.md`](docs/DEPENDENCIAS_EXTERNAS.md) | Sistemas externos y variables de configuración de cada uno. |
| [`docs/PRUEBA_FIRMA_LOCAL.md`](docs/PRUEBA_FIRMA_LOCAL.md) | Probar de punta a punta la firma y el correo en local (simulador de Eclisoft, SMTP, endpoints públicos `firma-publica`). |
| [`docs/FUNCIONALIDADES_MIGRADAS.md`](docs/FUNCIONALIDADES_MIGRADAS.md) | Endpoints migrados y elementos omitidos (con motivo). |
| [`docs/DECISIONES.md`](docs/DECISIONES.md) | Decisiones de diseño, desviaciones y limitaciones/pendientes. |
| [`docs/modulos/`](docs/modulos) | Notas funcionales detalladas por módulo (heredadas; ver aviso en su README). |
