# Modulo Entidad (Fase 4a + 4b - Equisigner)

Configuracion de entidad de firma (plantillas, textos, parametros de firma electronica)
migrada desde el sistema legacy Equisigner. Modulo de **solo lectura** desde la API; se mantiene
sincronizado via el motor ETL de
[EtlMigracionDatos](../EtlMigracionDatos/EtlMigracionDatosImplementacion.md).

> **Fase 4a:** `ObtenerTodosEntidades` (equivalente al `Buscar()` legacy).
>
> El modulo `GestionPortalInterno` (Grupo, PermisoVisualizacion, UsuarioEntidad,
> GrupoEntidadRelacion, GrupoUsuarioEntidadRelacion) fue retirado por no ser necesario
> (no existe logica de negocio ni tablas legacy en produccion que lo requieran), por lo que
> las operaciones `ObtenerEntidadesPorGrupo`, `ObtenerEntidadesNoAsignadasPorGrupo` y
> `ObtenerEntidadesPorUsuario` fueron eliminadas junto con sus endpoints.

## Endpoints

### `GET /api/equisigner/entidad`

Retorna todas las configuraciones de entidad de firma activas (`EsEliminado = false`), incluyendo
la `Aplicacion` relacionada. Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosEntidadesRespuestaDto`):**

```json
[
  {
	"id": "00000000-0000-0000-0000-000000000000",
	"descripcion": "Contrato de Vida",
	"otp": 6,
	"mesesVigencia": 12,
	"clase": 1,
	"subClase": 1,
	"tipoDocumento": "PDF",
	"subirGestorDocumental": 1,
	"tipoDocumentoEnvio": 1,
	"posicionFirma": "1,1",
	"aplicacionId": "00000000-0000-0000-0000-000000000000",
	"aplicacionDescripcion": "portal de administracion de Equisigner"
  }
]
```

## Modelo de datos

- **`EntidadFirmaEntidad`** (`[Equisigner].[Entidad]`): `Id` (Guid), `Descripcion` (corrige el typo
  legacy `Descipcion`), `Otp` (int?), `TextoContenido`, `TextoAceptacion`, `TextoRechazo`,
  `TextoRecordatorio`, `TextoExpirado` (texto libre), `MesesVigencia`, `Clase`, `SubClase`,
  `TipoDocumento` (`[MaxLength(250)]`), `SubirGestorDocumental`, `TramaSubidaGestorDocumental`,
  `TramaDescargaGestorDocumental` (texto libre), `TipoDocumentoEnvio`, `PosicionFirma`
  (`[MaxLength(50)]`), FK `AplicacionId (Guid)` -> `AplicacionEntidad.Id`, mas auditoria
  (`IAuditable`) y borrado logico (`ISoftDelete`). Se nombra `EntidadFirmaEntidad` para evitar
  colision con el nombre del modulo padre `Entidad`.
- **`EntidadCorrelacionIdEntidad`** (`[Equisigner].[EntidadCorrelacionId]`): mantiene la relacion
  entre el `Id` legacy (`long`) y el nuevo `Id` (`Guid`), necesaria mientras convivan ambos
  sistemas (enfoque *Strangler Fig*).

## ETL

Las definiciones ETL de este modulo estan en `EntidadEtlDefiniciones.cs` y se registran
automaticamente en `EtlCatalogoTablas` (Fase topologica 2, pasos 1 y 2). El `Id` destino se
calcula de forma deterministica con `HASHBYTES('MD5', ...)` sobre el `Id` legacy, igual que en el
modulo [Aplicacion](../Aplicacion/AplicacionImplementacion.md). El FK `AplicacionId` se resuelve
aplicando el mismo hash deterministico usado por `Aplicacion` sobre el `AplicacionId` legacy,
evitando una consulta adicional de correlacion.

## Migraciones

Tablas creadas por la migracion EF Core `InicialEquisigner` (migración inicial consolidada) sobre `BddEquisignerContext` (ver
`Infrastructure/Persistence/Migrations/`). La migracion fue generada correctamente; su aplicacion a la base de
datos (`dotnet ef database update --context BddEquisignerContext`) quedo pendiente por falta de
conectividad al servidor SQL en el momento de la implementacion.

Las operaciones `ObtenerEntidadesPorGrupo`, `ObtenerEntidadesNoAsignadasPorGrupo` y
`ObtenerEntidadesPorUsuario`, que dependian del modulo `GestionPortalInterno`, fueron retiradas.
