# Módulo Gestión

Soporta el portal interno (frontend): usuarios con permiso de visualización, grupos de entidades/usuarios y la consulta de solicitudes
con restricción por grupos. El contrato HTTP exacto que consume el frontend está en su `docs/CONTRATO_API.md`; este documento describe cómo
lo cumple el backend, el esquema de tablas nuevo y las suposiciones tomadas donde el contrato no decía nada.

## Estructura

```
Features/Gestion/
  Dominio/                   Grupo, GrupoEntidad, GrupoUsuarioEntidad, PermisoVisualizacion, UsuarioEntidad (entidades EF)
  UsuariosEntidad/           9 casos de uso (crear, actualizar, eliminar, por id, filtros, permisos, por email, por grupo, no asignados)
  Grupos/                    9 casos de uso (crear, actualizar, eliminar, por id, filtros, agregar/quitar entidad, agregar/quitar usuario)
  Entidades/                 3 casos de uso (por grupo, no asignadas por grupo, entidades permitidas por usuario)
  Solicitudes/               3 casos de uso de orquestación sobre Firmas (consultar paginado, detalle básico, documentos)
  Fachada/                   Endpoints /Gestion/*, DTO del contrato, mapeadores y envoltura
  GestionModule.cs           AddGestion / MapGestion
Infrastructure/Persistence/Desarrollo/SembradoDesarrollo.cs   Migraciones + siembra, solo Development
```

Cada caso de uso es un manejador (`*Manejador`, registrado por convención) con su DTO y su validador FluentValidation. A diferencia de
Firmas, **los casos de uso de Gestión no tienen `PuntoEntrada` propio**: la única superficie HTTP del módulo es la fachada
`/Gestion/*` (no hay rutas `/api/gestion/*` duplicadas). Los endpoints solo enlazan, invocan y mapean (`Mapeadores.cs`).

## Esquema (migración `AgregarModuloGestion`)

Esquema `Equisigner`. Las cinco tablas son nuevas; no se modifica ninguna tabla existente.

| Tabla | Columnas | Restricciones |
|---|---|---|
| `PermisoVisualizacion` | `Id` int (sin identidad), `Descripcion` nvarchar(100) NOT NULL | PK; índice único en `Descripcion`. Siembra (`HasData`): 1 = Visualizador, 2 = Administrador |
| `UsuarioEntidad` | `Id` int identidad, `Nombres`/`Apellidos`/`Email` nvarchar(200) NOT NULL, `PermisoVisualizacionId` int, `EstaActivo` bit, auditoría, borrado lógico | FK a `PermisoVisualizacion` (NO ACTION); índice único filtrado `UX_UsuarioEntidad_Email` sobre `Email` `WHERE [EsEliminado] = 0` |
| `Grupo` | `Id` int identidad, `NombreGrupo` nvarchar(200) NOT NULL, `EstaActivo` bit, auditoría, borrado lógico | PK |
| `GrupoEntidad` | `Id` int identidad, `GrupoId`, `EntidadId` (uniqueidentifier, FK a `Entidad`), `ConexionActiva` bit, auditoría | FK a `Grupo` y `Entidad` (NO ACTION); índice único `(GrupoId, EntidadId)` |
| `GrupoUsuarioEntidad` | `Id` int identidad, `GrupoId`, `UsuarioEntidadId`, `ConexionActiva` bit, auditoría | FK a `Grupo` y `UsuarioEntidad` (NO ACTION); índice único `(GrupoId, UsuarioEntidadId)` |

Notas:

- `Entidad` es la tabla de Firmas (`EntidadFirmaEntidad`); no se duplica.
- El script revisado (`dotnet ef migrations script InicialEquisigner AgregarModuloGestion`) solo contiene `CREATE TABLE`, `INSERT` del catálogo de
  permisos y `CREATE INDEX`. El bloque `IF EXISTS (... identity_columns ...) SET IDENTITY_INSERT` que EF genera alrededor del `INSERT` es inofensivo
  (la tabla no tiene identidad, por lo que no se ejecuta).
- La migración se aplicó y probó contra SQL Server (LocalDB) al arrancar la API en Development (ver "Verificación").
- **Siembra del catálogo de permisos**: `HasData` es idempotente por clave primaria y forma parte de la migración. Los ids replican
  `ConstantesLegacy.PermisosDeVisualizacion` (Normal = 1, Administrador = 2) para ser compatibles con datos legacy; la descripción del 1 es
  "Visualizador" (la que muestra el contrato) y la del 2 "Administrador" (comparación exacta en el frontend).

## Identificadores públicos de catálogos (`IdLegacy`)

El frontend usa números para estado, entidad y tipo (`estadoId: 2`), mientras que las tablas de Firmas usan `Guid`. La fachada expone como id
público el **`IdLegacy`** (el mismo criterio que ya aplica `BuscarSolicitudUnicaSinDocumento`). Consecuencias:

- `Estado/Buscar` y `Entidad/Buscar` solo listan filas con `IdLegacy`; las creadas directamente en destino sin `IdLegacy` no son direccionables
  desde el frontend (hoy el catálogo viene del ETL, que siempre lo informa).
- `Grupo/AgregarEntidad`, `QuitarEntidad` y los filtros `estadoId`/`entidadId`/`tipoId` resuelven `IdLegacy` → `Guid`. Un id público que no existe
  en `Solicitud/GetByFilters` produce una página vacía; en `AgregarEntidad`/`QuitarEntidad`, 404.

## Endpoints `/Gestion/*` ↔ casos de uso

Todos fuera del prefijo `/api`. Envoltura `{ datos, codigo, mensaje }` con nulos explícitos (excepto `Documento/Descargar`). Errores de
validación/negocio: `{ mensaje, errores? }` con 400/404 (middleware global).

| # | Método y ruta | Caso de uso (manejador) | Notas de contrato |
|---|---|---|---|
| 1 | `POST Solicitud/GetByFilters` | `ConsultarSolicitudesManejador` → `BuscarSolicitudesManejador.EjecutarPaginadoAsync` | `datos: { total, page, pageSize, data }`; ver "Consulta de solicitudes" |
| 2 | `GET Solicitud/Buscar/Unico/Guid?guid=` | `BuscarSolicitudBasicaManejador` → `BuscarSolicitudUnicaSinDocumentoManejador` | No existe: HTTP 200 con `datos: null, codigo: 404`; `guid` inválido: 400 |
| 3 | `GET Estado/Buscar` | `ObtenerTodosEstadosManejador` (Firmas) | `[ { id, descipcion } ]` |
| 4 | `GET Entidad/Buscar` | `ObtenerTodosEntidadesManejador` (Firmas) | `[ { id, descipcion } ]` |
| 5 | `GET Documento/Descargar?guid=` | `DescargarDocumentosSolicitudManejador` → `ObtenerDocumentosPorSolicitud` + `DescargarDocumento` | Arreglo de base64 sin envoltura; `[]` si no hay documentos |
| 6 | `GET UsuarioEntidad/ObtenerPermisosByEmail?email=` | `ObtenerPermisosPorEmailManejador` | Desconocido/inactivo: HTTP 200, `datos: null, codigo: 404` |
| 7 | `POST UsuarioEntidad/GetByFilters` | `BuscarUsuariosEntidadManejador` | Filtros "contiene", sin distinguir mayúsculas; orden por id |
| 8 | `GET UsuarioEntidad/GetById?id=` | `ObtenerUsuarioEntidadPorIdManejador` | Plano; 404 si no existe |
| 9 | `POST UsuarioEntidad/Crear` | `CrearUsuarioEntidadManejador` | Respuesta `datos: null` |
| 10 | `PUT UsuarioEntidad/Actualizar` | `ActualizarUsuarioEntidadManejador` | Parcial: claves ausentes = sin cambio |
| 11 | `DELETE UsuarioEntidad/Eliminar?id=` | `EliminarUsuarioEntidadManejador` | Borrado lógico |
| 12 | `GET UsuarioEntidad/PermisosVisualizacion` | `ObtenerPermisosVisualizacionManejador` | `[ { id, descripcion } ]` |
| 13 | `GET UsuarioEntidad/BuscarPorGrupo?grupoId=` | `BuscarUsuariosPorGrupoManejador` | `[ { usuarioId, nombres, apellidos, email, conexionActiva } ]` |
| 14 | `GET UsuarioEntidad/BuscarNoAsignadosPorGrupo?grupoId=` | `BuscarUsuariosNoAsignadosPorGrupoManejador` | `[ { id, nombres, apellidos, email } ]` |
| 15 | `POST Grupo/GetByFilters` | `BuscarGruposManejador` | Paginado |
| 16 | `GET Grupo/GetById?id=` | `ObtenerGrupoPorIdManejador` | `datos.grupo` anidado |
| 17 | `POST Grupo/Crear` | `CrearGrupoManejador` | Siempre activo |
| 18 | `PUT Grupo/Actualizar` | `ActualizarGrupoManejador` | `{ id, nombreGrupo, estaActivo }` |
| 19 | `DELETE Grupo/Eliminar?id=` | `EliminarGrupoManejador` | Borrado lógico |
| 20 | `POST Grupo/AgregarEntidad` | `AgregarEntidadAGrupoManejador` | Alta o reactivación |
| 21 | `DELETE Grupo/QuitarEntidad` (cuerpo JSON) | `QuitarEntidadDeGrupoManejador` | Baja lógica (`conexionActiva = false`) |
| 22 | `POST Grupo/AgregarUsuario` | `AgregarUsuarioAGrupoManejador` | Alta o reactivación |
| 23 | `DELETE Grupo/QuitarUsuario` (cuerpo JSON) | `QuitarUsuarioDeGrupoManejador` | Baja lógica |
| 24 | `GET Entidad/BuscarPorGrupo?grupoId=` | `BuscarEntidadesPorGrupoManejador` | `[ { entidadId, descripcion, conexionActiva } ]` (`descripcion` bien escrito) |
| 25 | `GET Entidad/BuscarNoAsignadasPorGrupo?grupoId=` | `BuscarEntidadesNoAsignadasPorGrupoManejador` | `[ { id, descipcion } ]` (typo del contrato) |

Las escrituras responden HTTP 200 `{ datos: null, codigo: 200, mensaje }` (el frontend solo mira el estado HTTP).
El test `ContratoGestionPruebas` valida que estas 25 rutas existen con su verbo y que la fachada no expone ninguna otra.

## Consulta de solicitudes (`Solicitud/GetByFilters`)

1. Valida (`ConsultarSolicitudesValidador`): `page >= 0`, `pageSize` entre 0 y 200, `fechaInicio <= fechaFin`.
2. Traduce `estadoId`/`entidadId`/`tipoId` (`IdLegacy` → `Guid`).
3. Si llegan `UsuarioEntidadId`/`UsuarioEntidadEmail` calcula las entidades permitidas (`ObtenerEntidadesPermitidasPorUsuarioManejador`): las entidades
   con asignación activa en los grupos activos y no eliminados a los que el usuario pertenece con asignación activa. Si el usuario es administrador no hay
   restricción; si no existe, está inactivo/eliminado o id y correo no coinciden, el resultado es vacío.
4. Delega en `BuscarSolicitudesManejador.EjecutarPaginadoAsync` (nuevo, parámetros opcionales; `EjecutarAsync` y su endpoint `/api/equisigner/solicitud`
   no cambian): conteo y `Skip/Take` en base de datos, orden `FechaIngreso` descendente y `Id` para un orden estable. Un solo viaje adicional carga los
   firmantes (`detalles`) de la página.
5. `solicitudId` (texto) filtra por "el Guid contiene el texto" sin distinguir mayúsculas; `identificacion` es igualdad exacta (como el núcleo).
6. Fechas: el frontend envía UTC (00:00 locales). Se convierten a hora de Ecuador (la `FechaIngreso` se guarda así) y `fechaFin` es **inclusiva hasta el
   final de su día local**.

## Datos de desarrollo

Solo en `Development` y controlado por la sección `Desarrollo` de `appsettings.Development.json` (`AplicarMigraciones`, `Sembrar`, `EmailAdministrador`):

- Al arrancar aplica las migraciones pendientes (proveedores relacionales) y siembra de forma **idempotente** (se puede reiniciar sin duplicar):
  - usuario administrador `admin@equisigner.example` (permiso Administrador; es el que usa el frontend por defecto);
  - catálogos mínimos por `IdLegacy` si faltan: estados (Guardado, Cancelado, Rechazado, Firmado, Enviado), tipos (Maestra, Normal), una aplicación y tres
    entidades (Formulario de clientes = 1, Fianzas = 3, Póliza = 19);
  - **solo si no existe ninguna solicitud**: 12 solicitudes de ejemplo (códigos `SOL-DEMO-001..012`) con un firmante y un PDF mínimo válido cada una,
    guardado con el almacén de documentos.
- `appsettings.json` (y por tanto QA/producción) fija `AplicarMigraciones = false` y `Sembrar = false`; fuera de Development no se ejecuta nada.
- Las pruebas de integración desactivan ambas opciones.

## Verificación realizada

Ver el resultado del E2E contra SQL Server LocalDB en `DECISIONES.md` (D-23) y el informe de la Fase B: la migración se aplicó al arrancar,
el flujo permisos → crear usuario → crear grupo → asignar entidad y usuario → consultar solicitudes (administrador y visualizador) → descargar documento
→ baja/reactivación → eliminar funcionó, y un segundo arranque no duplicó la siembra.

## Suposiciones (no sustentadas por el contrato; cada una está en `DECISIONES.md`)

| Id | Suposición |
|---|---|
| S-01 | Correo único entre usuarios no eliminados, sin distinguir mayúsculas; al eliminar un usuario el correo queda libre. |
| S-02 | Eliminar usuario/grupo es borrado lógico (`EsEliminado`); sus asignaciones se conservan pero dejan de listarse y de conceder acceso. |
| S-03 | `AgregarEntidad`/`AgregarUsuario` sobre una asignación ya activa devuelve 400 ("ya está asignada"); sobre una desactivada la reactiva. |
| S-04 | `QuitarEntidad`/`QuitarUsuario` es idempotente si ya estaba desactivada y devuelve 404 si nunca estuvo asignada. |
| S-05 | `BuscarNoAsignados*` solo ofrece usuarios activos (y entidades con `IdLegacy`) sin ninguna fila de asignación; las desactivadas se reactivan desde el listado "por grupo". |
| S-06 | Un usuario inactivo (`EstaActivo = false`) no tiene permisos: `ObtenerPermisosByEmail` responde "sin permisos" y no ve solicitudes. |
| S-07 | Para ver una solicitud, el usuario no administrador necesita que, en un mismo grupo activo, tanto su pertenencia como la entidad tengan `conexionActiva`. |
| S-08 | Los nombres de grupo no son únicos (el contrato no lo pide). No se impide eliminar al último administrador. |
| S-09 | `GetByFilters` de usuarios y grupos se ordena por `id` (el frontend no envía orden). `pageSize` máximo 200. |
| S-10 | `Solicitud/Buscar/Unico/Guid` interpreta el guid primero como `IdDependiente` (flujo de notificaciones) y si no, como id de solicitud; `parametros` se devuelve `{}` porque el modelo no almacena parámetros de evento. |
| S-11 | Ids de permisos tomados de `ConstantesLegacy` (1 Visualizador, 2 Administrador); el ejemplo del contrato (1 Administrador) es ilustrativo, el frontend compara por descripción. |
| S-12 | Las operaciones de escritura responden HTTP 200 (no 201) con `datos: null`. |
