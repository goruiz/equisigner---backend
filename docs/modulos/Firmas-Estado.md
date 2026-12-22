# Módulo Estado (Equisigner)

Catálogo de estados de una solicitud. Módulo de **solo lectura** desde la API (no se exponen operaciones de Crear/Editar/Eliminar).
Cada estado se identifica de forma estable por su **`Codigo`**, definido en `CodigosCatalogo.Estados`
(`GUARDADO`, `CANCELADO`, `FALLIDO`, `RECHAZADO`, `FIRMADO`, `ENVIADO`, `REPROCESAR`, `REPROCESADO_EXITOSO`, `REPROCESADO_FALLIDO`,
`REPROCESADO_ENVIADO`, `REPROCESAR_FINANZAS`, `REPROCESAR_FINANZAS_EXITOSO`).

## Endpoints

### `GET /api/equisigner/estado`

Retorna todos los estados no eliminados (`EsEliminado = false`). Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosEstadosRespuestaDto`):**

```json
[
  {
    "id": "00000000-0000-0000-0000-000000000000",
    "codigo": "FIRMADO",
    "descripcion": "Firmado",
    "activo": true
  }
]
```

## Modelo de datos

- **`EstadoEntidad`** (`[Equisigner].[Estado]`): `Id` (Guid), `Codigo` (único, máx. 50), `Descripcion`, `Activo`, más
  auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).

## Uso desde el código

- La lógica de negocio nunca referencia un estado por su `Guid`: usa `CodigosCatalogo.Estados.X` y resuelve el id con
  `db.ObtenerEstadoIdAsync(codigo)` (`CatalogosExtensiones`), que lanza `NotFoundAppException` si el catálogo no lo tiene.
- Las consultas comparan por `EstadoEntidad.Codigo`.
- Los códigos numéricos de estado que esperan los sistemas CRM se traducen en `Redireccion/EnviarRedireccionCrm`.

## Datos y migraciones

El catálogo base (`CodigosCatalogo.Estados.Todos`, ids fijos) lo siembra el modelo con `HasData`, de modo que lo inserta la migración `Inicial` y también lo tienen las pruebas con proveedores sin migraciones.
