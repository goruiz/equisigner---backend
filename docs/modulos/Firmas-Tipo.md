# Módulo Tipo (Equisigner)

## Origen legacy
Tabla `dbo.Tipo` (`Id bigint identity`, `Descipcion varchar(200)`, `Estado bit`, `Fecha datetimeoffset`).
Es un catálogo puro referenciado por `dbo.Solicitud.TipoId` (no está relacionado con `Usuario`/`Menu`).
Datos reales en producción: 2 filas (`Maestra`, `Normal`).

## Destino
- Esquema: `Equisigner`.
- Tabla: `Tipo` (`Id` Guid, `Descripcion`, `Activo`, auditoría, soft-delete).
- Correlación: `TipoCorrelacionId` (`Id` Guid ↔ `IdLegacy` long).

## ETL
Fase topológica 1 (catálogo sin FKs salientes). El `Id` destino se calcula de forma determinista:
`HASHBYTES('MD5', CONCAT('Tipo_', CAST(Id AS VARCHAR(20))))`.

Definido en `TipoEtlDefiniciones.cs`, registrado en `EtlCatalogoTablas.cs`.

## Endpoints
- `GET /api/equisigner/tipo/` → `ObtenerTodosTiposPuntoEntrada` (lista completa, solo lectura).

## Integración con Solicitud
Ya implementada:
- `SolicitudEntidad.TipoId` (FK opcional a `Tipo.TipoEntidad`).
- El ETL de `Solicitud` (`SolicitudEtlDefiniciones.cs`) resuelve `TipoId` legacy al Guid destino
  con el mismo `HASHBYTES('MD5', CONCAT('Tipo_', ...))` usado en el ETL de `Tipo`.
- `CrearSolicitudManejador` asigna `TipoId` recibido en el DTO al crear una solicitud individual.
- `CrearSolicitudMaestraManejador` resuelve `TipoId = Maestra` vía `TipoCorrelacionIdEntidad`
  (`IdLegacy == ConstantesLegacy.Tipo.Maestra`) para las solicitudes maestras.
- `BuscarSolicitudesManejador` permite filtrar por `TipoId`.
- `ObtenerSolicitudPorGuidManejador` y `BuscarSolicitudesRespuestaDto` exponen `TipoId` en las
  respuestas de consulta.

## Pendiente
- Ninguno.
