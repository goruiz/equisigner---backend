# Envíos de Firma Masiva

## Propósito

Este módulo implementa el paso ④ del asistente de Firma Masiva: confirmar el envío de una carga ya validada en el paso ②, procesarla en segundo plano y consultar el lote resultante.

Al confirmar se guarda un **lote** con una fila de detalle por cada fila `Listo` de la carga, en estado `EnCola`, y se encola su procesamiento en Hangfire. El trabajo crea una solicitud de EquiSigner por fila, que envía el correo de firma al destinatario (ver [Procesamiento](#procesamiento)).

Los identificadores `Guid` del backend corresponden al tipo `Guid` del frontend y no deben representarse como `string` genérico ni como números.

## Tablas

### `Equisigner.LoteFirmaMasiva`

Implementa auditoría (`FechaCreacion`, `CreadoPor`, `FechaModificacion`, `ModificadoPor`) y borrado lógico (`EsEliminado`, `FechaEliminacion`, `EliminadoPor`).

| Columna | Tipo | Detalle |
|---|---|---|
| `Id` | `uniqueidentifier` | PK |
| `EntidadId` | `uniqueidentifier` | FK a `Equisigner.Entidad` (`Restrict`) |
| `Descripcion` | `nvarchar(100)` | Período o descripción ingresada en el paso ① |
| `NombreArchivoExcel` | `nvarchar(260)` | Nombre del Excel confirmado |
| `RutaEntrada` | `nvarchar(500)` | Ruta de entrada relativa vigente al confirmar |
| `ClaveIdempotencia` | `uniqueidentifier` | Generada por el front. Única |
| `Estado` | `nvarchar(30)` | `EnCola`, `Procesando`, `Terminado`, `TerminadoConErrores` |
| `EnProceso` | `bit` | `1` desde que se crea hasta que termina el procesamiento |
| `TotalDocumentos`, `Enviados`, `Errores` | `int` | Conteos |
| `UsuarioEmail` | `nvarchar(200)` | Claim `email` de quien confirmó |
| `HangfireJobId` | `nvarchar(100)` | Id del trabajo de Hangfire que procesa el lote |
| `FechaInicioProceso`, `FechaFinProceso` | `datetime2` | Inicio y fin del procesamiento |

`CreadoPor` guarda el Guid del claim `sub` (o `ClaimTypes.NameIdentifier`), o `Guid.Empty` si no viene.

### `Equisigner.LoteFirmaMasivaDetalle`

Implementa solo auditoría.

| Columna | Tipo | Detalle |
|---|---|---|
| `Id` | `uniqueidentifier` | PK |
| `LoteId` | `uniqueidentifier` | FK a `LoteFirmaMasiva` (`Cascade`) |
| `FilaExcel` | `int` | Número de fila del Excel |
| `Identificacion` | `nvarchar(20)` | |
| `Nombres` | `nvarchar(250)` | |
| `Correo` | `nvarchar(200)` | |
| `Celular` | `nvarchar(20)` | Normalizado (sin espacios ni guiones) |
| `CorreoCopia` | `nvarchar(200)` | Opcional |
| `Codigo` | `nvarchar(100)` | Opcional |
| `ArchivoPdf` | `nvarchar(260)` | Nombre del PDF en la carpeta de entrada |
| `Estado` | `nvarchar(20)` | `Pendiente`, `Enviado`, `Error` |
| `SolicitudId` | `uniqueidentifier` | Solicitud original creada en EquiSigner. **Sin FK**: `Equisigner.Solicitud` la administra el módulo Firmas, que además tiene un ETL |
| `Error` | `nvarchar(1000)` | Mensaje del último error de envío |
| `Intentos` | `int` | |
| `FechaEnvio` | `datetime2` | |
| `CopiadoSalida`, `FechaCopiadoSalida` | `bit`, `datetime2` | El PDF firmado ya se copió a la carpeta de salida (ver [Copia del PDF firmado a la carpeta de salida](#copia-del-pdf-firmado-a-la-carpeta-de-salida)) |

### Índices

| Índice | Tabla | Columnas | Detalle |
|---|---|---|---|
| `UX_LoteFirmaMasiva_ClaveIdempotencia` | `LoteFirmaMasiva` | `ClaveIdempotencia` | Único |
| `UX_LoteFirmaMasiva_EntidadEnProceso` | `LoteFirmaMasiva` | `EntidadId` | Único filtrado: `[EnProceso] = 1 AND [EsEliminado] = 0` |
| `UX_LoteFirmaMasivaDetalle_LoteFila` | `LoteFirmaMasivaDetalle` | `LoteId`, `FilaExcel` | Único |
| `IX_LoteFirmaMasivaDetalle_SolicitudId` | `LoteFirmaMasivaDetalle` | `SolicitudId` | |

Los estados se guardan como texto (`HasConversion<string>()`). La configuración está en el bloque `// FirmaMasiva` de `Infrastructure/Persistence/BddEquisignerContext.cs`.

## Endpoints

Sin autenticación por ahora (ver `docs/DECISIONES.md`).

| Método | Ruta | Operación |
|---|---|---|
| `POST` | `/api/firma-masiva/envios` | Confirmar envío |
| `GET` | `/api/firma-masiva/envios` | Listado paginado de lotes (bandeja) |
| `GET` | `/api/firma-masiva/envios/{id}` | Detalle de un lote |

### Confirmar envío

`POST /api/firma-masiva/envios` — `multipart/form-data`

| Campo | Tipo | Detalle |
|---|---|---|
| `EntidadId` | `Guid` | Obligatorio |
| `Descripcion` | `string` | Obligatoria, máximo 100 |
| `ClaveIdempotencia` | `Guid` | Obligatoria, distinta de `Guid.Empty`. La genera el front una vez por confirmación |
| `ListosEsperados` | `int` | Cantidad de filas `Listo` que el usuario vio en el paso ③ |
| `Archivo` | archivo `.xlsx` | El mismo Excel validado |

Respuesta `200 OK`:

```json
{
  "loteId": "3f2b8c1e-6a4d-4e8b-9c1a-2b7d5e9f0a11",
  "estado": "EnCola",
  "totalDocumentos": 3
}
```

Flujo:

1. Valida los campos del formulario.
2. **Idempotencia:** si ya existe un lote con esa `ClaveIdempotencia`, devuelve ese lote con la misma respuesta y no crea nada. Protege del reintento automático del interceptor del front. Si dos peticiones con la misma clave llegan a la vez, la que pierde contra el índice único vuelve a leer y devuelve el lote de la otra.
3. La entidad debe estar habilitada para Firma Masiva y tener `IdLegacy`, porque EquiSigner crea las solicitudes por ese identificador.
4. **Revalidación:** vuelve a ejecutar `ValidarCargaFirmaMasivaManejador` con el Excel y la carpeta actuales y toma las filas `Listo`. Si son 0, o si la cantidad no coincide con `ListosEsperados`, rechaza la confirmación para que el usuario vuelva a validar.
5. **Bloqueo por entidad:** si la entidad ya tiene un lote con `EnProceso = 1` no eliminado, rechaza la confirmación. El índice único filtrado `UX_LoteFirmaMasiva_EntidadEnProceso` lo garantiza también en la base cuando dos confirmaciones llegan a la vez.
6. Guarda en una transacción el lote (`EnCola`, `EnProceso = 1`, `Enviados = 0`, `Errores = 0`) y un detalle `Pendiente` por cada fila `Listo`.
7. Después del commit, encola `ProcesarLoteFirmaMasivaTrabajo` y guarda el id del trabajo en `HangfireJobId`. Si la respuesta es por idempotencia (lote existente) no se encola nada. Si `Enqueue` falla, el lote queda `TerminadoConErrores` con `EnProceso = 0`, sus filas en `Error` ("No se pudo encolar el envío"), y responde 400 `No se pudo iniciar el envío. Intente nuevamente.`

Errores:

| Código | Mensaje | Causa |
|---:|---|---|
| `400` | `La solicitud contiene errores de validación.` (con `errores`) | Campos del formulario inválidos |
| `400` | `El tipo de documento no está habilitado para envío masivo` | Entidad sin configuración activa |
| `400` | `El tipo de documento no tiene identificador legacy; no se puede enviar` | `Entidad.IdLegacy` nulo |
| `400` | `No hay documentos listos para enviar` | La revalidación no tiene filas `Listo` |
| `400` | `La carpeta o el Excel cambiaron desde la validación (antes {n} listos, ahora {m}). Vuelva a validar.` | La cantidad de `Listo` cambió |
| `400` | `Ya hay un envío en proceso para este tipo de documento. Espere a que termine.` | Bloqueo por entidad |
| `400` | `No se pudo iniciar el envío. Intente nuevamente.` | No se pudo encolar el trabajo en Hangfire |
| `400` | Mensajes de la validación de carga | Excel inválido, columnas faltantes, carpeta inaccesible, etc. (ver `CargaEnvio/CargaEnvioImplementacion.md`) |
| `404` | `No se encontró 'EntidadFirma'…` | Entidad inexistente o eliminada |

### Listar lotes (bandeja)

`GET /api/firma-masiva/envios`

Parámetros de query, todos opcionales:

| Parámetro | Tipo | Detalle |
|---|---|---|
| `entidadId` | `Guid` | Filtra por tipo de documento |
| `estado` | `string` | `EnCola`, `Procesando`, `Terminado` o `TerminadoConErrores` (sin distinguir mayúsculas). Otro valor, incluido un número → 400 |
| `fechaDesde` | fecha | `FechaCreacion` desde ese día (00:00) |
| `fechaHasta` | fecha | `FechaCreacion` hasta ese día **completo**. Si `fechaDesde > fechaHasta` → 400 |
| `texto` | `string` | Busca, sin distinguir mayúsculas, en `Descripcion`, `NombreArchivoExcel` y `UsuarioEmail`. Máximo 100 caracteres → si no, 400 |
| `pageNumber` | `int` | Igual que los demás listados paginados: por defecto 1 (un valor menor que 1 se toma como 1) |
| `pageSize` | `int` | Igual que los demás listados paginados: por defecto 10 (un valor menor que 1 se toma como 10). Máximo 100 → si no, 400 |

- Excluye los lotes eliminados (`EsEliminado = 1`).
- Ordena por `FechaCreacion` descendente (el más reciente primero).
- Es de solo lectura y no carga los detalles de los lotes.
- Los errores de validación responden 400 con `{ "mensaje", "errores": [...] }`. Un valor que no se puede convertir al tipo (por ejemplo, `pageSize=abc` o un `entidadId` que no es Guid) lo rechaza ASP.NET antes de la validación: 400 sin cuerpo.

Respuesta `200 OK`, con el mismo formato (`totalRecords`, `data`) que los demás listados paginados. `totalRecords` es el total con los filtros aplicados, sin paginar:

```json
{
  "totalRecords": 1,
  "data": [
    {
      "id": "3c2324ab-d11d-4d5c-9956-d7f60d2e8944",
      "entidadId": "cb935e88-6c5f-4d95-c815-5b0ab5c7d715",
      "entidadDescripcion": "Formulario 107",
      "descripcion": "2025",
      "nombreArchivoExcel": "plantilla-firma-masiva.xlsx",
      "estado": "TerminadoConErrores",
      "enProceso": false,
      "totalDocumentos": 2,
      "enviados": 1,
      "errores": 1,
      "usuarioEmail": "usuario@equinoccial.com",
      "fechaCreacion": "2026-11-25T09:34:53.1784793",
      "fechaInicioProceso": "2026-11-25T09:34:54.5268187",
      "fechaFinProceso": "2026-11-25T09:35:04.2198",
      "firmados": 0,
      "rechazados": 0,
      "vencidos": 0,
      "pendientesFirma": 1,
      "otrosEstadosFirma": 0
    }
  ]
}
```

Como en el resto de la API, **las propiedades `null` no aparecen** (`WhenWritingNull`): `usuarioEmail` falta si el lote se confirmó sin claim `email`, y `fechaInicioProceso` / `fechaFinProceso` faltan mientras el lote no empezó o no terminó.

Cada elemento trae además los conteos de estado de firma (ver [Seguimiento del estado de firma](#seguimiento-del-estado-de-firma)): `firmados`, `rechazados`, `vencidos`, `pendientesFirma` y `otrosEstadosFirma`. Se calculan solo para los lotes de la página, con una consulta adicional para todos ellos.

Ejemplos:

```http
GET /api/firma-masiva/envios?entidadId=cb935e88-6c5f-4d95-c815-5b0ab5c7d715&estado=TerminadoConErrores
GET /api/firma-masiva/envios?fechaDesde=2026-11-01&fechaHasta=2026-11-30&texto=2025
GET /api/firma-masiva/envios?pageNumber=2&pageSize=20
```

### Consultar lote

`GET /api/firma-masiva/envios/{id}`

Respuesta `200 OK` (detalles ordenados por `filaExcel`). Ejemplo de un lote procesado con una fila enviada y otra con error de envío:

```json
{
  "id": "3c2324ab-d11d-4d5c-9956-d7f60d2e8944",
  "entidadId": "cb935e88-6c5f-4d95-c815-5b0ab5c7d715",
  "entidadDescripcion": "Formulario 107",
  "descripcion": "2025",
  "estado": "TerminadoConErrores",
  "totalDocumentos": 2,
  "enviados": 1,
  "errores": 1,
  "usuarioEmail": "usuario@equinoccial.com",
  "fechaCreacion": "2026-11-25T09:34:53.1784793",
  "fechaInicioProceso": "2026-11-25T09:34:54.5268187",
  "fechaFinProceso": "2026-11-25T09:35:04.2198",
  "firmados": 0,
  "rechazados": 0,
  "vencidos": 0,
  "pendientesFirma": 1,
  "otrosEstadosFirma": 0,
  "copiadosSalida": 0,
  "detalles": [
    {
      "filaExcel": 2,
      "identificacion": "1050258431",
      "nombres": "Juan Pérez",
      "correo": "juan@correo.com",
      "celular": "0991234567",
      "archivoPdf": "1050258431.pdf",
      "estado": "Enviado",
      "solicitudId": "a16aca4d-3e9a-4197-8242-b50f5aa6bdba",
      "fechaEnvio": "2026-11-25T09:35:02.9334834",
      "copiadoSalida": false,
      "estadoFirma": "EnProcesoFirma",
      "descripcionEstadoFirma": "Guardado",
      "fechaVigencia": "2027-10-25T09:34:57.1021723"
    },
    {
      "filaExcel": 3,
      "identificacion": "1700000001",
      "nombres": "Prueba",
      "correo": "prueba@correo.com",
      "celular": "0991234568",
      "archivoPdf": "1700000001.pdf",
      "estado": "Error",
      "error": "No se pudo consultar los datos del cliente en el microservicio ni en la base local.",
      "copiadoSalida": false,
      "estadoFirma": "SinSolicitud"
    }
  ]
}
```

Campos de estado de firma (ver [Seguimiento del estado de firma](#seguimiento-del-estado-de-firma)):

| Nivel | Campo | Detalle |
|---|---|---|
| Lote | `firmados`, `rechazados`, `vencidos` | Filas en `Firmado`, `Rechazado`, `Vencido` |
| Lote | `pendientesFirma` | Filas en `PendienteFirma` + `EnProcesoFirma` |
| Lote | `otrosEstadosFirma` | Filas en `Otro` |
| Lote | `copiadosSalida` | Filas cuyo PDF firmado ya se copió a la carpeta de salida |
| Detalle | `copiadoSalida` | `true` si el PDF firmado ya se copió a la carpeta de salida (siempre presente) |
| Detalle | `fechaCopiadoSalida` | Cuándo se copió; no aparece mientras no se haya copiado |
| Detalle | `estadoFirma` | Enum `EstadoFirmaDetalle` (siempre presente) |
| Detalle | `descripcionEstadoFirma` | `Descripcion` de `Equisigner.Estado` de la última solicitud. Útil sobre todo para `Otro` |
| Detalle | `fechaEstadoFirma` | `FechaIngreso` de la última solicitud; solo en `Firmado`, `Rechazado` y `Otro` |
| Detalle | `motivoRechazo` | Solo en `Rechazado` (si EquiSigner lo registró) |
| Detalle | `fechaVigencia` | `FechaVigencia` de la solicitud original |

Las filas `SinSolicitud` no cuentan en ningún conteo.

**Las propiedades con valor `null` no aparecen en la respuesta**, por la configuración global `DefaultIgnoreCondition = WhenWritingNull` de `Features/*/*Module.cs`. Por ejemplo: `fechaInicioProceso` y `fechaFinProceso` faltan mientras el lote no empezó o no terminó; en cada detalle, `solicitudId`, `fechaEnvio`, `error`, `descripcionEstadoFirma`, `fechaEstadoFirma`, `motivoRechazo` y `fechaVigencia` faltan cuando no aplican; `usuarioEmail` falta si la petición no traía el claim `email`. El front debe tratar una propiedad ausente como `null`.

`404 Not Found` si el lote no existe o está eliminado.

## Procesamiento

### Cola `firma_masiva`

`ProcesarLoteFirmaMasivaTrabajo` (`Envios/Procesar/`) se ejecuta en la cola de Hangfire `firma_masiva` (`[Queue("firma_masiva")]`, `[AutomaticRetry(Attempts = 0)]`). El servidor de Hangfire de esta API escucha `firma_masiva` y `default` (`AddHangfireServer` en `ServiciosExtension.cs`).

Motivo: el storage de Hangfire es compartido. Un servidor con código anterior (por ejemplo, el de dev antes de desplegar esta versión) solo escucha `default`, así que no toma un trabajo de Firma Masiva que no conoce; lo procesa un servidor con el código actual.

### Flujo del trabajo

1. Carga el lote con sus detalles. Si no existe o está eliminado, registra y termina. Si ya está `Terminado` o `TerminadoConErrores`, termina sin hacer nada (protege contra una doble ejecución).
2. Pasa el lote a `Procesando` y fija `FechaInicioProceso` si no tenía.
3. Obtiene la carpeta de entrada y el `IdLegacy` de la entidad. Si la entidad ya no está habilitada, no tiene `IdLegacy` o la carpeta no es accesible, marca **todas** las filas `Pendiente` como `Error` con ese mensaje y cierra el lote.
4. Recorre las filas `Pendiente` por `FilaExcel`, **una por una** (sin paralelismo):
   1. Lee `{carpetaEntrada}/{ArchivoPdf}`. Si ya no existe → `Error` "El PDF ya no está en la carpeta de entrada".
   2. Pasa el PDF por `IPreparadorPdfFirmaMasiva` (ver abajo).
   3. Llama a `CrearSolicitudManejador` (módulo Firmas) con `Entidad = IdLegacy`, `Identificacion`, `Email = Correo`, `Celular`, `EnvioLink = 1`, `Archivo = [pdf]`, `EmailNotificantes = CorreoCopia`, `Codigo` y `Usuario = UsuarioEmail` del lote. Ese manejador crea la solicitud y envía los correos.
   4. **Éxito:** `SolicitudId`, `Estado = Enviado`, `FechaEnvio`, `Intentos + 1`, y se guarda en ese momento (un `SaveChanges` por fila), para que el avance sobreviva a un reinicio. Después mueve el PDF a `_PROCESADOS` (ver abajo).
   5. **Error en la fila:** `Estado = Error`, `Error` con el mensaje (los errores de validación se unen con `; `, máximo 1000 caracteres), `Intentos + 1`, se guarda y se continúa con la siguiente. Una fila nunca detiene el lote.
5. Cierra el lote: recalcula `Enviados` y `Errores` desde los detalles, `Estado = TerminadoConErrores` si hay errores o `Terminado` si no, `EnProceso = 0` y `FechaFinProceso`.

Si ocurre una excepción **fuera** del recorrido de filas (por ejemplo, la base no responde), se registra, el trabajo queda fallido en Hangfire y se intenta liberar el lote con un contexto nuevo: `EnProceso = 0`, `Estado = TerminadoConErrores`, `FechaFinProceso`. Las filas que siguen `Pendiente` **no** se cambian, para poder reanudarlas en ④c, y se cuentan en `Errores` (no se procesaron). Si esa liberación también falla, solo se registra.

El usuario de las solicitudes es `UsuarioEmail` del lote. `CrearSolicitudManejador` toma el `CreadoPor` de los documentos de `IHttpContextAccessor`, que en Hangfire es nulo, así que queda `Guid.Empty`.

### Idempotencia por fila

Una fila que ya tiene `SolicitudId` se marca `Enviado` sin volver a crear la solicitud. Junto con el estado del lote (un lote terminado no se vuelve a procesar), evita solicitudes duplicadas si el trabajo se ejecuta dos veces.

Límite conocido: si EquiSigner crea la solicitud pero falla el guardado del `SolicitudId` (la base deja de responder justo en ese momento), la fila queda `Pendiente` y una reanudación volvería a crear la solicitud.

### Carpeta `_PROCESADOS`

Después de enviar una fila, su PDF se **mueve** a `{carpetaEntrada}/_PROCESADOS/{yyyyMMdd}_{loteId:N}/`, donde la fecha es la de `FechaInicioProceso` (todos los PDFs del lote quedan en la misma carpeta). La carpeta se crea si no existe y, si ya hay un archivo con el mismo nombre, se sobrescribe. Si mover falla, solo se registra una advertencia y la fila sigue `Enviado`.

`_PROCESADOS` es una subcarpeta de IN: la validación de carga solo lista los PDFs directos de IN, así que los ya enviados no vuelven a aparecer.

### Punto de extensión del PDF

`IPreparadorPdfFirmaMasiva.PrepararAsync(entidadId, pdf, ct)` transforma el PDF antes de crear la solicitud. La implementación registrada, `PreparadorPdfFirmaMasivaSinCambios`, lo devuelve tal cual. Aquí irán el aplanado y las firmas institucionales con QR (servicio `FIRMARDOCUMENTOQR`), según lo que confirme el equipo.

## Seguimiento del estado de firma

El estado de firma de cada fila se **calcula al leer** desde las tablas de EquiSigner. No se guarda nada nuevo en las tablas de Firma Masiva y **no requiere migración**. Lo resuelve `Seguimiento/ConsultaEstadoFirmaFirmaMasiva` (solo lectura, `AsNoTracking`), usado por el detalle y por el listado.

### Regla de la última solicitud

EquiSigner no actualiza la solicitud original (`Id = X`, `IdDependiente = X`, estado Guardado). Al pre-firmar marca `SolicitudValida = 1` en esa fila; al firmar o rechazar **inserta una fila nueva** con `IdDependiente = X` (estado Firmado o Rechazado, `FechaIngreso` = fecha del evento, y `MotivoRechazo` en el rechazo).

El estado vigente de una fila del lote es el de la **última** `Equisigner.Solicitud` con `IdDependiente = detalle.SolicitudId`, ordenada por `FechaIngreso` descendente y por `Id` para desempatar. Los códigos de estado se comparan con `ConstantesLegacy.Estados` sobre `Estado.IdLegacy`.

### Estados (`EstadoFirmaDetalle`)

| Valor | Cuándo |
|---|---|
| `SinSolicitud` | La fila no tiene `SolicitudId` (está `Pendiente` o `Error` de envío) |
| `PendienteFirma` | Última solicitud en Guardado, `SolicitudValida` distinto de 1 y `FechaVigencia >= ahora` (hora de Ecuador) |
| `EnProcesoFirma` | Última solicitud en Guardado con `SolicitudValida = 1`: el destinatario pre-firmó y el worker de firma aún no registró el resultado |
| `Firmado` | Última solicitud en Firmado |
| `Rechazado` | Última solicitud en Rechazado |
| `Vencido` | Última solicitud en Guardado, `SolicitudValida` distinto de 1 y `FechaVigencia < ahora` |
| `Otro` | Cualquier otro estado (Cancelado, Fallido, Expirado…); `descripcionEstadoFirma` trae su descripción. También si la fila tiene `SolicitudId` pero no existe ninguna solicitud con ese `IdDependiente` (`descripcionEstadoFirma` = "Solicitud no encontrada en EquiSigner") |

### Consulta

Una sola consulta SQL por llamada (una para el lote en el detalle; una para todos los lotes de la página en el listado). Por cada fila con `SolicitudId` usa `OUTER APPLY (SELECT TOP(1) ... WHERE IdDependiente = SolicitudId ORDER BY FechaIngreso DESC, Id DESC)` con el join a `Estado`, y una subconsulta por PK para la `FechaVigencia` de la solicitud original. No lee `Documento` ni contenido de PDFs.

`Equisigner.Solicitud` no tiene índice sobre `IdDependiente` (revisado en dev). Con volumen de producción conviene crearlo (lo administra el módulo Firmas):

```sql
CREATE NONCLUSTERED INDEX IX_Solicitud_IdDependiente
    ON Equisigner.Solicitud (IdDependiente, FechaIngreso DESC, Id DESC)
    INCLUDE (EstadoId, SolicitudValida, FechaVigencia);
```

## Copia del PDF firmado a la carpeta de salida

Equivalente al legacy `NotificacionFirmaFormulario107` / `RespuestaFirmaDocumentos.guardarPDFenCarpeta`: cuando el destinatario firma, el PDF firmado se copia a la carpeta OUT del tipo de documento.

### Disparo: observador de firma

`POST /api/equisigner/solicitud/firmar` (`FirmarSolicitudManejador`, módulo Firmas) notifica a los `IObservadorSolicitudFirmada` registrados después de firmar, y también en la salida temprana cuando la solicitud ya estaba firmada (`EsReintento = true`). Firma Masiva lo implementa en `Salida/ObservadorSalidaFirmaMasiva` (registrado en `ServiciosExtension.cs`). El manejador de firma no conoce Firma Masiva: ejecuta cada observador aislado, con `CancellationToken.None`, y si falla solo registra el error; la firma no se ve afectada. Ver la sección del punto de extensión en `src/Equisigner.Api/Features/Firmas/Solicitud/SolicitudImplementacion.md`.

### Flujo del observador

1. Busca la fila del lote con `SolicitudId` = solicitud original firmada (lote no eliminado). Si no hay, retorna sin hacer nada: es el caso de cualquier firma que no es de Firma Masiva. Si hubiera más de una (no debería), usa la más reciente y registra una advertencia.
2. Si la fila ya tiene `CopiadoSalida = 1`, retorna (**idempotente**). En un reintento registra que ya estaba copiado.
3. Obtiene la carpeta de salida de la entidad (`IConfiguracionFirmaMasiva.ObtenerCarpetaSalidaAsync`). Si la configuración no existe o `GuardarFirmadosEnSalida = 0`, retorna. **No exige `Activo`**: un lote enviado antes de desactivar la entidad igual copia sus firmados.
4. Lee los `Documento` de la solicitud **Firmado** (ordenados por `FechaCreacion`) desde el almacén de documentos. Si no hay o alguno está vacío, registra una advertencia y retorna **sin** marcar la fila.
5. Escribe cada PDF (ver nombre abajo) de forma **atómica**: primero `{nombre}.{guid}.tmp` en la misma carpeta y luego lo mueve sobre el destino; el temporal se borra si quedó.
6. Marca la fila `CopiadoSalida = 1`, `FechaCopiadoSalida`, con su propio `DbContext`, y registra el lote, la fila, la solicitud y la ruta de destino.
7. Los errores de E/S, permisos o configuración se propagan al manejador de firma, que los registra; la fila queda sin marcar.

### Carpeta y nombre del archivo

- **Carpeta:** `{Raiz}/{RutaSalida}` (en Linux, `Raiz_linux`). `RutaSalida` debe ser relativa, sin `.` ni `..`, sin rutas absolutas ni UNC, y quedar dentro de la raíz; si no, `ReglaNegocioException` con un mensaje claro. Si la raíz no existe: "No se puede acceder a la carpeta de Firma Masiva". Si la carpeta de salida no existe, **se crea**, como el legacy.
- **Carpeta plana**, como el legacy: sin subcarpetas por año ni por lote.
- **Nombre:** el nombre del PDF original de la fila (`ArchivoPdf`, sin carpeta) con el sufijo **`_signed`** antes de la extensión, para distinguir el firmado del original. Si la solicitud firmada tiene varios documentos (no ocurre con el Formulario 107), desde el segundo se agrega el número. Se conserva la extensión original; si no tiene, se usa `.pdf`. Si el nombre ya termina en `_signed` (sin distinguir mayúsculas), no se duplica.

  | Original (`ArchivoPdf`) | Documento | Nombre en OUT |
  |---|---|---|
  | `1050258431.pdf` | 1.º | `1050258431_signed.pdf` |
  | `1050258431.pdf` | 2.º | `1050258431_signed_2.pdf` |
  | `1050258431.pdf` | 3.º | `1050258431_signed_3.pdf` |
  | `F107-1050258431.pdf` | 1.º | `F107-1050258431_signed.pdf` |
  | `1050258431.PDF` | 1.º | `1050258431_signed.PDF` |
  | `1050258431` | 1.º | `1050258431_signed.pdf` |
  | `x_signed.pdf` | 1.º | `x_signed.pdf` |

  **Diferencia con el legacy:** el legacy guardaba el firmado como `{cédula}.pdf`, sin sufijo. Negocio decidió agregar `_signed`.
- **Sobrescritura:** si ya existe un archivo con ese nombre en OUT, se reemplaza (el legacy borraba el anterior). El PDF original no se toca: está en IN (o en `IN/_PROCESADOS/…`) y el firmado se escribe con otro nombre en OUT.

### Reintento manual de una copia fallida

No hay un trabajo de respaldo que reintente las copias (decisión tomada). Si una copia falló (por ejemplo, la carpeta no era accesible), se reintenta **volviendo a llamar a `POST /api/equisigner/solicitud/firmar` con los mismos datos**: como la solicitud ya está firmada, el manejador entra por la salida temprana, no vuelve a firmar y notifica al observador, que copia solo si `CopiadoSalida = 0`.

Filas firmadas que no se copiaron (solo lectura):

```sql
SELECT l.Id AS LoteId, l.Descripcion, d.FilaExcel, d.ArchivoPdf, d.SolicitudId
FROM Equisigner.LoteFirmaMasivaDetalle d
JOIN Equisigner.LoteFirmaMasiva l ON l.Id = d.LoteId
JOIN Equisigner.ConfiguracionFirmaMasiva c ON c.EntidadId = l.EntidadId AND c.EsEliminado = 0
WHERE l.EsEliminado = 0 AND c.GuardarFirmadosEnSalida = 1 AND d.CopiadoSalida = 0
  AND EXISTS (SELECT 1 FROM Equisigner.Solicitud s JOIN Equisigner.Estado e ON e.Id = s.EstadoId
              WHERE s.IdDependiente = d.SolicitudId AND e.IdLegacy = 6);
```

## Pendientes (④c)

- **Reintentos y reanudación:** reintentar filas en `Error` y reanudar lotes interrumpidos con filas `Pendiente`.
- **Correo de resumen** al terminar el lote.
