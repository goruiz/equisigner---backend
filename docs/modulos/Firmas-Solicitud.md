# Solicitud (núcleo de Firmas)

## Alcance

Módulo central de Firmas: `Solicitud`, `SolicitudDetalle` y `Documento`, junto con todo el flujo que los rodea: creación (individual, maestra, masiva y acreditada), firma (síncrona con ECLISOFT y asíncrona por cola), rechazo, anulación, firma fallida y reprocesos, notificaciones por correo, redirección al CRM, descarga de documentos y webhook de confirmación de firma.

Código en `src/Equisigner.Api/Features/Firmas/Solicitud/`, un caso de uso por carpeta (`PuntoEntrada` + `Manejador` + DTOs + `Validador`). La lista completa de rutas está en [FUNCIONALIDADES.md](../FUNCIONALIDADES.md).

## Contrato HTTP

- Las rutas son `/api/equisigner/<recurso>`.
- **Sin sobre.** Cada operación responde con su DTO directo: `201` al crear, `200` al consultar o firmar, `202` al encolar, `204` si no hay nada pendiente. Los errores salen por `ManejadorErroresMiddleware` con `{ mensaje, errores? }`: `400` validación o regla de negocio, `404` no encontrado, `503` firma en curso, `500` error no controlado.
- **Ids de catálogo siempre `Guid`** (`estadoId`, `entidadId`, `subEntidadId`, `tipoId`). El código estable del catálogo (`Estado.Codigo`, `Entidad.Codigo`) se usa para lógica interna y se expone como `codigo` en los catálogos.
- **Un único DTO por operación.** No hay DTO paralelo para otro formato de cliente.
- Los lotes (`/masiva`, `/generar-masivo`) responden `{ exitosos, fallidos, resultados[] }` (`Solicitud/ResultadoMasivoDto<T>`) y reportan éxito o fallo por elemento sin abortar el lote.

## Modelo

| Tabla | PK | Notas |
|---|---|---|
| `Solicitud` | `Guid` | FK a `Estado`, `Entidad`, `SubEntidad` (Entidad) y `Tipo`. `IdDependiente` apunta a la solicitud original; en una solicitud nueva, a sí misma |
| `SolicitudDetalle` | `Guid` | Firmantes de una solicitud maestra. FK a `Solicitud` y `Estado`; `Orden` define la cadena de firma |
| `Documento` | `Guid` | FK a `Solicitud` y `SolicitudDetalle`; `Activo` y `FechaCreacion` vía `IAuditable`. **El contenido vive solo en el almacén** (`RutaArchivo`); no hay columna `Base64` (D-29) |
| `Reproceso` | `Guid` | Firmas fallidas pendientes de reenviar. Sin tabla de detalle: la trazabilidad se deja en logs estructurados |

Los cambios de estado no mutan la fila original: rechazar, anular, firmar o fallar **inserta una solicitud hija** con `IdDependiente` apuntando a la original, y marca `SolicitudValida = 1` en la original (excepto la anulación por identificación). Los estados se resuelven por `Estado.Codigo` con `CodigosCatalogo.Estados` y `CatalogosExtensiones.ObtenerEstadoIdAsync`.

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/solicitud` | Busca solicitudes con filtros opcionales (`estadoId`, `entidadId`, `tipoId`, `identificacion`, `usuario`, `fechaIngresoDesde`, `fechaIngresoHasta`) |
| `GET` | `/solicitud/{id}` | `{ solicitud, documentos[{id,nombre,extension,tipo,base64}] }` |
| `GET` | `/solicitud/unico?guid=` | Solicitud vigente por `IdDependiente` con sus documentos (`{ solicitud, documentos[] }`, Base64) |
| `GET` | `/solicitud/unico/{guid}/sin-documento` | Lo mismo sin documentos; `404` si no existe |
| `GET` | `/solicitud/ultimo-estado` | Último estado por `identificacion`, `entidadId` y `subEntidadId`: `{ solicitud, cliente, documentos, documentoValidacion }`; `404` si no hay |
| `GET` | `/solicitud/ultimo-estado/{guid}` | Última solicitud firmada o rechazada por guid dependiente; mismo formato |
| `GET` | `/solicitud-detalle?solicitudId=` | Firmantes de una solicitud, ordenados por `Orden` |
| `GET` | `/solicitud-detalle/completo` | Firmantes por rango de fechas con su solicitud maestra y cliente |
| `GET` | `/solicitud-detalle/{id}` | `{ solicitudMaestra, detalle, documentos }` (el estado es el del propio detalle) |
| `GET` | `/documento?solicitudId=` | Metadatos de los documentos de una solicitud (sin binario) |
| `GET` | `/documento/{id}/descargar` | Binario del documento |
| `POST` | `/solicitud` | Crea una solicitud individual (`201`) |
| `POST` | `/solicitud/maestra` | Crea una solicitud maestra (`201`) |
| `POST` | `/solicitud/masiva` | Crea un lote de firmantes (`SolicitudDetalle`) |
| `POST` | `/solicitud/generar-masivo` | Crea un lote de solicitudes completas |
| `POST` | `/solicitud/acreditada` | Crea una solicitud de firma certificada vía ECLISOFT Onboarding |
| `POST` | `/solicitud/firmar` | Firma síncrona (con o sin OTP). Idempotente |
| `POST` | `/solicitud-detalle/firmar` | Firma un detalle de solicitud masiva. Idempotente |
| `POST` | `/solicitud/pre-firmar` · `/solicitud/pre-firmar-masivos` | Encolan la firma asíncrona en Azure Service Bus (`202`, sin cuerpo) |
| `POST` | `/solicitud/rechazar` | Rechaza una solicitud o un detalle |
| `POST` | `/solicitud/anular` · `/solicitud/anular/guid` | Anulan por identificación y entidad, o por id exacto |
| `POST` | `/solicitud/fallar` | Registra una firma fallida |
| `POST` | `/solicitud/reprocesos/ejecutar` | Reenvía a Service Bus los reprocesos pendientes |
| `POST` | `/solicitud/{guid}/reenviar` | Reenvía el enlace de una solicitud individual (requiere autenticación) |
| `POST` | `/solicitud-detalle/{guid}/reenviar` | Reenvía la notificación de un detalle masivo → `{ enviado }` |
| `POST` | `/solicitud-detalle/enviar?guidDocumento=&guid=` | Envía al siguiente firmante pendiente; `204` si ya no quedan |

## Crear solicitud

`POST /solicitud` recibe:

```json
{
  "entidadId": "guid", "subEntidadId": "guid?",
  "identificacion": "...", "email": "...", "celular": "...",
  "codigo": "?", "envioLink": 0,
  "archivo": ["<pdf base64>"], "archivoFormulario": "<html>",
  "emailNotificantes": "?", "usuario": "?", "pagina": "?",
  "firmarP12": false, "firmanteFirmarP12": "?",
  "webhookConfirmacionFirma": { }, "cliente": { }
}
```

Responde `201` con `{ id, estadoId, entidadId, subEntidadId, tipoId, usuario, codigo, identificacion, celular, email, fechaIngreso, fechaVigencia, urlFirma, emailNotificantes, pagina, firmarP12, firmanteFirmarP12 }`. Una entidad inexistente devuelve `404`.

- **`FechaVigencia`**: `FechaIngreso + EntidadFirma.MesesVigencia`; no es un campo de entrada.
- **`UrlFirma`**: URL base de la credencial `EQUISIGNERFIRMASIMPLE` más el `Id` de la solicitud.
- **Documentos**: `archivo` (hasta 10 PDF en Base64, 20 MB cada uno) o `archivoFormulario` (HTML); se exige al menos uno. Cada PDF debe poder abrirse con PDFsharp y el HTML debe contener etiquetas y `html` o `body`. Si llegan ambos, se validan los dos y se guarda solo el PDF generado desde el formulario. La conversión usa `IHtmlToPdfClient` contra Gotenberg (`GotenbergUrl`, endpoint `/forms/chromium/convert/html`). Todo se valida y convierte antes de sincronizar el cliente o persistir. Se crea un `Documento` por PDF efectivo en la misma transacción que la solicitud, con nombre `Identificacion - ENTIDAD - yyyyMMddhhmmss+contador` (fecha de Ecuador), extensión `.pdf` y tipo `application/pdf`; el almacén se limpia si algo falla.
- **Cliente**: `SincronizarClienteDesdeMicroservicioManejador` se ejecuta antes de crear, fuera de la transacción. Prefiere el microservicio (credencial `MICROSERVICIOSCONSULTARCLIENTE`), luego la BD local y luego los datos recibidos. Si la credencial no existe o el microservicio falla, registra un aviso y continúa (D-30).
- **Después del commit**, en modo best-effort (un error se registra y nunca revierte la creación): notificación por correo al firmante y a `EmailNotificantes`, callback de redirección a `Aplicacion.UrlRedireccion` y despacho al CRM.
- **`SignUuid` y `DocId`** se generan localmente como GUID; el valor real lo asigna ECLISOFT al firmar.

La solicitud **maestra** genera la identificación con el prefijo `SOL-M-` más 14 caracteres de un Guid, usa `TipoId = Maestra`, no notifica ni redirige. La **acreditada** sincroniza el cliente, autentica contra ECLISOFT Onboarding (`ECLISOFTAUTENTICACIONONBOARDING`) y sube el único documento requerido con los datos del cliente a `ECLISOFTGENERARFIRMAONBOARDING`; queda en estado `ENVIADO` con `SignUuid` y `UrlFirma` de ECLISOFT, y notifica si `envioLink = 1`. Los lotes procesan cada elemento con el flujo individual, con concurrencia 5 (`SemaphoreSlim`).

## Correos por tipo de envío

El envío al siguiente firmante (`POST /solicitud-detalle/enviar`) conserva el documento del firmante anterior y separa los destinatarios: el firmante recibe su solicitud y `EmailNotificantes` recibe solo la notificación para responsables, sin copia del correo principal.

| Tipo | Destinatario | Plantilla (`PLANTILLACORREOELECTRONICO` + sufijo) | Asunto | Texto de entidad | Adjuntos |
|---|---|---|---|---|---|
| 1 | Firmante | `SOLICITUD` | SOLICITUD DE FIRMA | `TextoContenido` | No |
| 2 | Firmante | `FIRMADO` | FIRMADO EXITOSAMENTE | `TextoAceptacion` | Documentos firmados |
| 3 | Firmante | `RECHAZADO` | RECHAZADO | `TextoRechazo` | No |
| 6 | Responsables | `NOTIFICANTES` | NOTIFICACIÓN | `TextoContenido` | No |
| 7 | Responsables | `NOTIFICANTESEXITO` | CONFIRMACIÓN DE FIRMA | `TextoContenido` | No |

Los tipos 6 y 7 se envían en mensajes independientes cuando llega `EmailNotificantes` junto con una solicitud o una firma exitosa. Los flujos que ya invocan por separado la plantilla de notificantes mantienen un único envío por destinatario y tipo. Lo mismo aplica al reenvío de detalles masivos y a la acreditada. El reenvío individual solo va al firmante.

Las cinco plantillas y las credenciales SMTP (`ENVIOCORREOELECTRONICO`) deben existir en el catálogo de credenciales del ambiente. Los placeholders `[NOMBRECLIENTE]`, `[ENTIDAD]`, `[DETALLE]`, `[LINK]`, `[EMAIL]`, `[EMAILSOLICITANTE]` y `[USUARIO]` se reemplazan al armar el cuerpo. El envío es best-effort: una aceptación SMTP no garantiza entrega y un fallo parcial no debe reprocesarse automáticamente. Código en `Features/Firmas/Notificaciones/EnviarNotificacionSolicitud/`.

## Reenvío de solicitud individual

`POST /solicitud/{guid}/reenviar` recibe solo el GUID y requiere autenticación. No crea una solicitud ni cambia su vigencia: envía al correo registrado el enlace original, sin notificar a `EmailNotificantes`. Puede pedirse cualquier día mientras la fecha y hora de Ecuador no superen `FechaVigencia`; no hay límite diario. La solicitud debe estar `GUARDADO` o `ENVIADO`, con `SolicitudValida = 0`, sin resultados terminales ni intentos de firma. Las solicitudes maestras no se admiten; para detalles masivos existe `/solicitud-detalle/{guid}/reenviar`.

La respuesta `200` incluye `solicitudId`, `enviado` y `fechaVigencia`, y significa que SMTP aceptó el mensaje, no que se entregó. Un GUID inexistente devuelve `404`; solicitud no reenviable, `400`; firma concurrente, `503`; fallo de configuración o SMTP, `500`. Una pérdida de respuesta SMTP deja la entrega incierta: revisar antes de reintentar para no duplicar correos. El bloqueo compartido con la firma individual usa la tabla `IntentoFirma`; no serializa rechazo ni anulación.

## Firma

### Síncrona (`POST /solicitud/firmar`)

`FirmarSolicitudManejador` orquesta el flujo contra ECLISOFT mediante `IEclisoftClient`/`EclisoftClient` (`FirmarSolicitud/Infraestructura/`): autentica, crea la solicitud en ECLISOFT con los datos del `Cliente`, sube cada `Documento`, genera y sube la imagen QR (`QRCoder`), genera el OTP, firma y consulta los documentos firmados. Las credenciales (`ECLISOFTAUTENTICACION(OTP)`, `ECLISOFTCREARSOLICITUD`, `ECLISOFTSUBIRDOCUMENTO`, `ECLISOFTSUBIRIMAGEN`, `ECLISOFTGENERAROTP`, `ECLISOFTFIRMARDOCUMENTO`, `ECLISOFTCONSULTARDOCUMENTOFIRMADO`) se resuelven desde el catálogo. Un fallo en un paso detiene el flujo con `ReglaNegocioException`. La respuesta es el DTO plano de la solicitud firmada; el request no lleva `subEntidadId`.

- **Idempotencia:** se consulta la solicitud `FIRMADO` más reciente para el GUID original y la misma identificación. Si tiene `SignUuid` y todos sus documentos son legibles, se devuelve sin llamar a ECLISOFT. Un registro firmado sin `SignUuid` o con documentos ilegibles requiere revisión y no se vuelve a firmar.
- **Lectura previa:** antes de llamar a ECLISOFT, la firma individual y la de detalle exigen documentos y leen todos sus contenidos no vacíos. Una lectura fallida detiene el proceso y no crea solicitud externa. Esto no garantiza idempotencia ante fallos posteriores a la creación en ECLISOFT.
- **Concurrencia y conciliación:** la tabla `[Equisigner].[IntentoFirma]` y un bloqueo de sesión de SQL Server por tipo y GUID de origen evitan firmas simultáneas: otra instancia recibe `503` y puede reintentar. Antes de crear la solicitud en ECLISOFT se registra una reserva única y permanente por tipo y origen; si la respuesta trae un identificador válido, se guarda enseguida como `SignUuid`. La solicitud o detalle firmado, sus metadatos de documentos y el cierre del intento se confirman juntos en una transacción; no hay transacción abierta durante el HTTP.
- **Archivos huérfanos:** los archivos se guardan antes del commit y un fallo puede dejarlos huérfanos. Revisarlos antes de eliminarlos, porque la confirmación SQL también puede ser incierta.
- **Intento sin resultado local verificable:** bloquea la repetición con `400` y requiere conciliación manual, aunque la respuesta de ECLISOFT se haya perdido y `SignUuid` esté vacío. Correlacionar por `Tipo`, `GuidOrigen`, `ContextoId`, `Identificacion`, `FechaInicio` y `SignUuid`, revisar los registros locales y coordinar con ECLISOFT. No liberar la reserva automáticamente: sin consultar al proveedor no se puede demostrar que la firma no ocurrió. La protección cubre solo los procesos que usan estos endpoints sobre la misma base.
- **Raíz marcada:** tras una firma exitosa se marca `SolicitudValida = 1` en la solicitud raíz antes de crear la nueva solicitud firmada. La anulación por guid también la marca; la anulación por identificación no.
- **Efectos posteriores:** `EnviarRedireccionCrmManejador` con el estado `FIRMADO` y, según el `Codigo` de la entidad, `NotificarGarantesAsync` (`FIANZAS`) o `EjecutarFiniquitoAsync` (`FINIQUITO`).

### Firma de detalle masivo (`POST /solicitud-detalle/firmar`)

Mismo patrón para un `SolicitudDetalle`; también idempotente y con su propia reserva en `IntentoFirma`. No notifica observadores.

### Pre-firma asíncrona

`PreFirmarManejador` y `PreFirmarMasivosManejador` encolan el payload en Azure Service Bus (`IColaPreFirmaClient`, `AmqpWebSockets`), con las credenciales `CONEXIONCOLASAZURE` / `CONEXIONCOLASMASIVAAZURE` (cadena de conexión en `Token`, nombre de cola en `Usuario`), y marcan `SolicitudValida = 1` en la solicitud o el detalle. Responden `202` sin cuerpo. No hay un consumidor en este proyecto: solo el productor.

## Rechazo

`POST /solicitud/rechazar` recibe `solicitudId`, `identificacion`, `email`, `celular`, `motivoRechazo`, `entidadId` (Guid) y `subEntidadId` opcional. `entidadId` debe coincidir con la entidad de la solicitud original. El manejador marca `SolicitudValida = 1` en la original, crea una **solicitud hija** `RECHAZADO` con `IdDependiente`, `MotivoRechazo` y `SolicitudValida = 0`, envía en modo best-effort la notificación (`PLANTILLACORREOELECTRONICORECHAZADO`) y ejecuta la redirección y el despacho CRM. Responde con la solicitud creada.

**Solicitud masiva:** `solicitudId` también puede ser el de un `SolicitudDetalle` (enlace de firma individual de un firmante). Se marca `SolicitudValida = 1` en el detalle y se crea un nuevo `SolicitudDetalle` rechazado con el mismo `SolicitudId` y `Orden`; no se crea ninguna `Solicitud`. La entidad que se valida es la de la maestra. Si el detalle ya fue firmado o rechazado, responde `400`. La cadena de firma se detiene: no se notifica al siguiente firmante ni se anulan la maestra ni los demás detalles.

## Anulación

`AnularSolicitudManejador` tiene dos operaciones que comparten la creación de la solicitud hija `CANCELADO` (con `Email`, `Celular` y `MotivoRechazo` vacíos y `SolicitudValida = 1`) y ejecutan la redirección. **No envía correo.**

- `POST /solicitud/anular?identificacion=&entidadId=&subEntidadId=`: busca la última solicitud vigente por identificación y entidad (orden por `FechaVigencia` descendente). No marca `SolicitudValida` en la original.
- `POST /solicitud/anular/guid?solicitudId=`: busca por `Id` exacto y sí marca la original.

## Firma fallida y reprocesos

`POST /solicitud/fallar` (`solicitudId`, `entidadId` Guid, `error`, …): marca `SolicitudValida = 1` en la original, crea la solicitud hija `FALLIDO` con `MotivoRechazo = Error`, despacha el CRM en modo best-effort y registra un reproceso (`RegistrarReprocesoManejador`, estado `REPROCESAR`, sin endpoint propio). No envía correo.

`POST /solicitud/reprocesos/ejecutar` (`EjecutarReprocesosManejador`): reenvía cada reproceso en estado `REPROCESAR` a Azure Service Bus (credencial `CONEXIONCOLASAZUREREPROCESOFIRMA`) y lo pasa a `REPROCESADO_ENVIADO`. Cada registro es independiente: un fallo no detiene el lote ni revierte envíos ya confirmados. Cada envío y cada fallo se registran con `ILogger`.

## Redirección y CRM

Tras crear, rechazar, anular, fallar o firmar, el sistema avisa a la aplicación asociada a la entidad:

- **Callback simple** (`Features/Firmas/Redireccion/EnviarRedireccionSolicitud/`): `POST` a `Aplicacion.UrlRedireccion` con `lookupkey`, `idAplicacion`, `outcome`, `idUnico` y `uniqueid`. `idUnico` depende de `TipoDocumentoEnvio`.
- **Subsistemas CRM** (`Features/Firmas/Redireccion/EnviarRedireccionCrm/`): `EjecutarParaSolicitudAsync(db, entidad, solicitud, codigoEstado)` lee `Aplicacion.Metodos` (lista separada por coma) y despacha a cada subsistema configurado, cada uno en su propio `try/catch`: `1` Formulario UAF (`INSERTARESTADOFORMULARIOUAF`), `2` Documentos Electrónicos (`INSERTARESTADODOCUMENTOSELECTRONICOS`), `3` Pólizas Electrónicas (`INSERTARESTADOPOLIZA`) y `5` Autorización de Débito (`INSERTARESTADOFORMULARIODEBITO`, `GET` con querystring). Se omite para la entidad `ConstantesNegocio.Parametros.CodigoEntidadExcluidaCrm` (`FINIQUITO`). Un diccionario interno traduce el código de estado al número que espera el CRM (`GUARDADO` = 1, `CANCELADO` = 2, `FALLIDO` = 4, `RECHAZADO` = 5, `FIRMADO` = 6, `ENVIADO` = 8, `REPROCESAR` = 14, …, `REPROCESAR_FINANZAS_EXITOSO` = 19), y `Entidad.CodigoIntegracion` / `Aplicacion.CodigoIntegracion` son los números que reciben esos sistemas.
- **Eventos de Fianzas y Finiquito** (`EnviarNotificacionCrmEventos/`): `NotificarGarantesAsync(identificacion)` envía `{"identificacion":"..."}` a la cola de la credencial `CONEXIONCOLASAZURENOTIFICARGARANTES`; `EjecutarFiniquitoAsync(codigo)` resuelve la credencial `EJECUTARFINIQUITO`, reemplaza `[ID]` en la URL y hace un `GET`. Ambos son best-effort.
- La anulación solo ejecuta el callback simple; no despacha al CRM.

## Descarga de documentos

`GET /documento/{id}/descargar` (`DescargarDocumentoManejador`):

1. Si la solicitud está `FIRMADO` y la entidad tiene `TramaDescargaGestorDocumental`, intenta descargar del **Gestor Documental** externo (`IGestorDocumentalDescargaClient`): REST estándar (credencial `DESCARGARDOCUMENTOGESTORDOCUMENTAL`; placeholders `[CLASE]`, `[SUBCLASE]`, `[TIPO_DOCUMENTO_IDENTIDAD]`, `[NOMBRE_ARCHIVO]`) o, para `FIANZAS`, SOAP alterno (`DESCARGARDOCUMENTOGESTORDOCUMENTALALTERNO`, placeholder `[NOMBRE_ARCHIVO]`, resultado `GetFileFianzasResult`).
2. Si la integración falla, no aplica o no devuelve contenido, cae al **almacén** de documentos (`RutaArchivo`).
3. Responde `200` con el archivo (`application/octet-stream`) o `404` si no existe o no hay contenido en ninguna fuente.

Las rutas relativas nuevas usan `/`; las existentes con `/` o `\` se resuelven con el separador del sistema operativo. Los archivos deben estar en el volumen compartido accesible desde todos los pods.

## Webhook de confirmación de firma

El sistema que crea la solicitud puede indicar un webhook al que EquiSigner avisa, **una sola vez por solicitud**, cuando la firma se completa. Es opcional. Código en `Features/Firmas/Solicitud/WebhookConfirmacionFirma/` (DTO, validador, cliente HTTP con HMAC, timeout, reintentos y verificación de IP resuelta, observador y registro de envíos).

### Contrato de entrada (`webhookConfirmacionFirma` en `POST /solicitud`)

```json
"webhookConfirmacionFirma": {
  "url": "https://receptor.ejemplo.com/api/webhooks/equisigner",
  "autenticacion": "Hmac",
  "secret": "secret-compartido-123",
  "eventos": ["SolicitudFirmada"],
  "referenciaExterna": "SIH-TRAMITE-000123",
  "cabeceras": { "apiKey": "abc123", "nombreCabeceraApiKey": "x-api-key", "adicionales": { "X-Tenant": "sih" } }
}
```

| Campo | Regla |
|-------|-------|
| `url` | Obligatoria, absoluta http/https, ≤ 2000. No se permiten hosts internos (localhost, loopback, 10/8, 172.16/12, 192.168/16, 169.254/16, 100.64/10, IPv6 locales) salvo `WEBHOOK_CONFIRMACION_FIRMA:PermitirHostsInternos = true` |
| `autenticacion` | `Ninguna` \| `Secret` \| `Hmac` \| `SecretYHmac`; por defecto `Hmac` |
| `secret` | Obligatorio salvo `Ninguna`; 16–256 caracteres |
| `eventos` | Sin repetidos; por defecto `SolicitudFirmada`. `SolicitudRechazada` y `SolicitudExpirada` están reservados y se rechazan hasta implementarse |
| `referenciaExterna` | ≤ 100; se devuelve en el payload |
| `cabeceras` | Máximo 10 adicionales, nombres RFC 7230, valores ≤ 500 sin saltos de línea; reservadas: `Host`, `Content-Type`, `Content-Length`, `Transfer-Encoding`, `Connection`, `X-Webhook-*` |

`PermitirHostsInternos` es `false` en `appsettings.json` (y por defecto) y `true` en `appsettings.Development.json`.

El campo `entidad` del payload que recibe el webhook es el **Guid** de la entidad (D-28); los receptores deben tratarlo como cadena.

### Persistencia (migración `AgregarWebhookConfirmacionFirma`)

Por decisión de negocio **nada se cifra**: la configuración y el historial quedan legibles en la BD para revisar cualquier novedad.

`Equisigner.Solicitud` (solo se llenan en el registro Guardado):

| Columna | Tipo | Contenido |
|---------|------|-----------|
| `WebhookUrl` | `nvarchar(2000) NULL` | URL del webhook |
| `WebhookConfiguracion` | `nvarchar(max) NULL` | JSON con autenticación, secret, eventos, referencia externa y cabeceras |
| `FechaEnvioWebhook` | `datetime2 NULL` | Fecha de la entrega exitosa; evita enviar dos veces |

`Equisigner.WebhookEnvio` (un registro por intento; índices por `SolicitudId` e `IdEvento`): `Id`, `SolicitudId`, `SolicitudFirmadaId`, `IdEvento` (igual en todos los reintentos, viaja en `X-Webhook-Id`), `Evento`, `Intento`, `Url`, `CabecerasEnviadas`, `CuerpoEnviado`, `FechaIntento`, `DuracionMs`, `CodigoHttp`, `Exitoso`, `Error`, `RespuestaCuerpo` (≤ 4000), `Origen` (`Automatico` | `Manual`).

Los logs solo van a la consola del contenedor; `WebhookEnvio` es la fuente para soporte:

```sql
SELECT Intento, FechaIntento, CodigoHttp, Exitoso, DuracionMs, Error, Url, CuerpoEnviado, RespuestaCuerpo
FROM Equisigner.WebhookEnvio WHERE SolicitudId = '<guid>' ORDER BY FechaIntento;
```

## Observadores de solicitud firmada

`FirmarSolicitudManejador` notifica a todas las implementaciones registradas de `IObservadorSolicitudFirmada` (`FirmarSolicitud/IObservadorSolicitudFirmada.cs`) con un `SolicitudFirmadaEvento(SolicitudOriginalId, SolicitudFirmadaId, EntidadId, EsReintento)`:

- **Flujo normal:** después de todas las etapas de firma, con `EsReintento = false`.
- **Salida temprana** (la solicitud ya estaba firmada): antes del `return`, con `EsReintento = true`. Volver a llamar a `/solicitud/firmar` sirve para reintentar lo que haga un observador.

Es **best-effort**: cada observador corre en su propio `try/catch`, sus errores solo se registran (`LogError` con el tipo del observador y los dos Ids) y no cambian la respuesta de la firma. Se invoca con `CancellationToken.None`. Las implementaciones deben ser **idempotentes**, porque el mismo evento puede llegar varias veces. `FirmarSolicitudDetalleManejador` no notifica observadores.

Implementaciones actuales: `ObservadorWebhookConfirmacionFirma` (webhook de arriba) y `ObservadorSalidaFirmaMasiva` (Firma Masiva: copia el PDF firmado a la carpeta OUT; ver [FirmaMasiva-Envios.md](FirmaMasiva-Envios.md)).

## Pendiente

- Consumidor de los mensajes que encolan pre-firma y pre-firma masiva: este proyecto solo es productor.
- Equivalentes de firma con OTP separado y firma de reproceso: no implementados.
