# Módulo Tipo (Equisigner)

Catálogo de tipos de solicitud, referenciado por `Solicitud.TipoId`. Datos base: `MAESTRA` y `NORMAL` (`CodigosCatalogo.Tipos`).

## Modelo de datos
- Esquema: `Equisigner`.
- Tabla: `Tipo` (`Id` Guid, `Codigo` único máx. 50, `Descripcion`, `Activo`, auditoría, borrado lógico).

## Endpoints
- `GET /api/equisigner/tipo` → `ObtenerTodosTiposPuntoEntrada` (lista completa, solo lectura; devuelve `id`, `codigo`, `descripcion`, `activo`).

## Integración con Solicitud
- `SolicitudEntidad.TipoId` (FK opcional a `TipoEntidad`).
- `CrearSolicitudManejador` asigna el tipo `NORMAL` y `CrearSolicitudMaestraManejador` el tipo `MAESTRA`, resueltos con `db.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.X)`.
- `BuscarSolicitudesManejador` permite filtrar por `TipoId` (Guid).
- `ObtenerSolicitudPorGuidManejador` y `BuscarSolicitudesRespuestaDto` exponen `TipoId` en las respuestas de consulta.

## Datos y migraciones
Los dos tipos base (`MAESTRA`, `NORMAL`, ids fijos) los siembra el modelo con `HasData`, por lo que los inserta la migración `Inicial`.
