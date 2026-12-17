# Módulo Estado (Fase 1 - Equisigner)

Catálogo de estados migrado desde el sistema legacy Equisigner. Módulo de **solo lectura** desde
la API (no se exponen operaciones de Crear/Editar/Eliminar); se mantiene sincronizado vía el
motor ETL de [EtlMigracionDatos](../EtlMigracionDatos/EtlMigracionDatosImplementacion.md).

## Endpoints

### `GET /api/equisigner/estado`

Retorna todos los estados activos (`EsEliminado = false`). Requiere autenticación
Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosEstadosRespuestaDto`):**

```json
[
  {
	"id": "00000000-0000-0000-0000-000000000000",
	"descripcion": "Pendiente",
	"activo": true
  }
]
```

## Modelo de datos

- **`EstadoEntidad`** (`[Equisigner].[Estado]`): `Id` (Guid), `Descripcion`, `Activo`, más
  auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).
- **`EstadoCorrelacionIdEntidad`** (`[Equisigner].[EstadoCorrelacionId]`): mantiene la relación
  entre el `Id` legacy (`long`) y el nuevo `Id` (`Guid`), necesaria mientras convivan ambos
  sistemas (enfoque *Strangler Fig*).

## ETL

Las definiciones ETL de este módulo están en `EstadoEtlDefiniciones.cs` y se registran
automáticamente en `EtlCatalogoTablas` (Fase 1, pasos 1 y 2). El `Id` destino se calcula de forma
determinística con `HASHBYTES('MD5', ...)` sobre el `Id` legacy, evitando una tabla de lookup
adicional durante la carga y garantizando idempotencia entre ejecuciones sucesivas del ETL.

## Migraciones

Tablas creadas por la migración EF Core `Fase1_CatalogosEstadoAplicacion` sobre
`BddEquisignerContext` (ver `Infrastructure/Persistence/Migrations/`).
