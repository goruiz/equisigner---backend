# Módulo Aplicacion (Fase 1 - Equisigner)

Catálogo de aplicaciones migrado desde el sistema legacy Equisigner. Módulo de **solo lectura**
desde la API; se mantiene sincronizado vía el motor ETL de
[EtlMigracionDatos](../EtlMigracionDatos/EtlMigracionDatosImplementacion.md).

## Endpoints

### `GET /api/equisigner/aplicacion`

Retorna todas las aplicaciones activas (`EsEliminado = false`). Requiere autenticación
Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosAplicacionesRespuestaDto`):**

```json
[
  {
	"id": "00000000-0000-0000-0000-000000000000",
	"descripcion": "portal de administracion de Equisigner",
	"urlRedireccion": "https://ejemplo.com",
	"metodos": "GET,POST",
	"activo": true
  }
]
```

## Modelo de datos

- **`AplicacionEntidad`** (`[Equisigner].[Aplicacion]`): `Id` (Guid), `Descripcion`,
  `UrlRedireccion`, `Metodos`, `Activo`, más auditoría (`IAuditable`) y borrado lógico
  (`ISoftDelete`).
- **`AplicacionCorrelacionIdEntidad`** (`[Equisigner].[AplicacionCorrelacionId]`): mantiene la
  relación entre el `Id` legacy (`long`) y el nuevo `Id` (`Guid`), necesaria mientras convivan
  ambos sistemas (enfoque *Strangler Fig*).

## ETL

Las definiciones ETL de este módulo están en `AplicacionEtlDefiniciones.cs` y se registran
automáticamente en `EtlCatalogoTablas` (Fase 1, pasos 1 y 2). El `Id` destino se calcula de forma
determinística con `HASHBYTES('MD5', ...)` sobre el `Id` legacy, igual que en el módulo
[Estado](../Estado/EstadoImplementacion.md).

## Migraciones

Tablas creadas por la migración EF Core `Fase1_CatalogosEstadoAplicacion` sobre
`BddEquisignerContext` (ver `Infrastructure/Persistence/Migrations/`).
