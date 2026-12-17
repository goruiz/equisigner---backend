# Solicitud (Núcleo de Firmas) — Fase 8, Iteración 1 y 2

## Alcance de esta iteración

Esta iteración cubre exclusivamente **entidades y operaciones de lectura** de los tres módulos
centrales del Núcleo de Firmas: `Solicitud`, `SolicitudDetalle` y `Documento`. Las operaciones de
escritura (generación, firma, rechazo, anulación, integración con el proveedor externo Eclisoft y
redirección/notificaciones) quedan para iteraciones posteriores de la Fase 8, dado el alto riesgo
y complejidad de ese flujo (ver el plan de migración del legacy
del sistema legacy de Equisigner).

## Constantes legacy

Los identificadores parametrizados en `Utilitarios/Constantes.cs` del sistema legacy (Estados,
Entidad, Tipo, Parametros, etc.) se centralizan en
`src/Equisigner.Api/Core/Utilitarios/ConstantesLegacy.cs`, como
espejo 1:1 de las clases anidadas del legacy. Estos valores son identificadores del sistema
**origen** (tipo `long`) y se usan unicamente para resolver el Guid destino via las tablas de
correlacion ETL (ej. `EstadoCorrelacionIdEntidad.Where(c => c.IdLegacy == ConstantesLegacy.Estados.Rechazado)`).
Cualquier nuevo Manejador que necesite un valor de `Constantes.cs` del legacy debe agregarlo a
`ConstantesLegacy` en lugar de redeclarar la constante localmente.

## Origen legacy

- Tablas: `dbo.Solicitud`, `dbo.SolicitudDetalle`, `dbo.Documento`.
- Controllers legacy: `SolicitudController`, `SolicitudDetalleController`, `DocumentoController`,
  `FirmaController` (integración Eclisoft, fuera de alcance en esta iteración).
- Rutas legacy: `Gestion/Solicitud/...`, `Gestion/Solicitud/Detalle/...`, `Gestion/Documento/...`.

**Decisión de convención de endpoints**: este proyecto **no replica**
las rutas legacy `Gestion/...`. Todos los endpoints migrados siguen la convención REST del repo
destino: `/api/equisigner/<recurso>`. El frontend consumidor se adaptará a esta convención.

## Hallazgo crítico: desfase entre el código legacy C# y el esquema real de producción

Antes de diseñar esta iteración se validó el esquema real de producción (`bdd-gia-equisigner`)
directamente vía consultas ADO.NET (`sys.columns`, `sys.foreign_keys`), siguiendo la lección
aprendida en la Fase 5 (`GestionPortalInterno`, declarada obsoleta por el mismo motivo). Se
confirmaron diferencias respecto a las entidades legacy C# (`Entidades/Solicitud.cs`,
`Entidades/SolicitudDetalle.cs`, `Entidades/Documento.cs`):

- `Solicitud` en producción tiene una columna `SubEntidadId` (FK adicional a `Entidad`) **no
  declarada** en el código legacy C#.
- `Documento` en producción tiene columnas `Estado` (bit) y `Fecha` (datetimeoffset) **no
  declaradas** en el código legacy C#.
- `Solicitud` y `SolicitudDetalle` usan PK `Guid` nativa (almacenada como `varchar(300)` en el
  origen) — **no requieren tabla de correlación**.
- `Documento` usa PK `bigint identity` — **sí requiere tabla de correlación**
  (`DocumentoCorrelacionId`), igual que los módulos de fases anteriores con PK numérica.

El diseño de esta iteración se basó en el esquema real validado, no únicamente en el código legacy.

## Destino (esquema `Equisigner`)

| Tabla destino | PK | Correlación | Notas |
|---|---|---|---|
| `Solicitud` | `Guid` nativo | No requiere | FKs a `Estado`, `Entidad`, `SubEntidad` (Entidad), `Tipo` |
| `SolicitudDetalle` | `Guid` nativo | No requiere | FKs a `Solicitud`, `Estado` |
| `Documento` | `Guid` (hash MD5 del `Id` legacy `bigint`) | `DocumentoCorrelacionId` | FKs a `Solicitud`, `SolicitudDetalle`; incluye `Activo` (ex `Estado`) y `FechaCreacion` (ex `Fecha`) vía `IAuditable` |

## ETL

Definido en `SolicitudEtlDefiniciones`, `SolicitudDetalleEtlDefiniciones` y
`DocumentoEtlDefiniciones` (fase topológica 5 — entidades hijas/transaccionales). Las tres
definiciones son **transaccionales** (`EsTransaccional = true`, usan `MERGE`), porque el mismo
registro puede cambiar de estado repetidamente (enviado → firmado → rechazado) durante toda la
convivencia Strangler Fig. Los FKs a catálogos (`Estado`, `Entidad`, `Tipo`) se resuelven con el
mismo hash MD5 determinístico usado por sus respectivos módulos, evitando consultas adicionales
de correlación.

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/equisigner/solicitud` | Busca solicitudes aplicando filtros opcionales (`estadoId`, `entidadId`, `tipoId`, `identificacion`, `usuario`, `fechaIngresoDesde`, `fechaIngresoHasta`) |
| `GET` | `/api/equisigner/solicitud/{id}` | Obtiene el detalle completo de una solicitud por Id |
| `GET` | `/api/equisigner/solicitud-detalle?solicitudId={id}` | Lista los firmantes (`SolicitudDetalle`) de una solicitud, ordenados por `Orden` |
| `GET` | `/api/equisigner/solicitud-detalle/{id}` | Obtiene el detalle de un firmante individual por Id |
| `GET` | `/api/equisigner/documento?solicitudId={id}` | Lista los metadatos de los documentos asociados a una solicitud (sin el binario) |
| `GET` | `/api/equisigner/documento/{id}/descargar` | Descarga el binario (Base64 → varbinary(max)) de un Documento |
| `POST` | `/api/equisigner/solicitud` | (Iteración 2) Genera una nueva solicitud de firma electrónica (flujo de entrada, sin dependencia de Eclisoft) |
| `POST` | `/api/equisigner/solicitud/{guid}/reenviar` | Reenvía al correo registrado el enlace de una solicitud individual pendiente y vigente; requiere autorización |
| `POST` | `/api/equisigner/solicitud/fallar` | Registra una firma fallida, creando una solicitud hija con estado `Fallido` y despachando el CRM |
| `POST` | `/api/equisigner/solicitud/reprocesos/ejecutar` | Reenvia a Azure Service Bus todos los reprocesos pendientes con estado `Reprocesar` |
| `POST` | `/api/equisigner/solicitud/acreditada` | Genera una solicitud de firma certificada (acreditada/biometrica) via ECLISOFT Onboarding |

## Correos por tipo de envío

El envío al siguiente firmante (`GET /api/equisigner/solicitud-detalle/enviar`) conserva el documento del firmante anterior, pero separa los destinatarios como el legacy `SolicitudDetalle.Enviar`: el firmante recibe su solicitud y `EmailNotificantes` recibe únicamente la notificación para responsables, sin copia del correo principal.

| Tipo legacy | Destinatario | Plantilla (`PLANTILLACORREOELECTRONICO` + sufijo) | Asunto | Texto de entidad | Adjuntos |
|---|---|---|---|---|---|
| 1 | Firmante | `SOLICITUD` | SOLICITUD DE FIRMA | `TextoContenido` | No |
| 2 | Firmante | `FIRMADO` | FIRMADO EXITOSAMENTE | `TextoAceptacion` | Documentos firmados |
| 3 | Firmante | `RECHAZADO` | RECHAZADO | `TextoRechazo` | No |
| 6 | Responsables | `NOTIFICANTES` | NOTIFICACIÓN | `TextoContenido` | No |
| 7 | Responsables | `NOTIFICANTESEXITO` | CONFIRMACIÓN DE FIRMA | `TextoContenido` | No |

El manejador compartido envía los tipos 6 y 7 en mensajes independientes cuando recibe `EmailNotificantes` junto con una solicitud o firma exitosa. Los flujos de creación que ya invocan por separado la plantilla de notificantes mantienen un único envío por destinatario y tipo. Esta separación también aplica al reenvío de detalles masivos y a la solicitud acreditada; corrige el envío anterior como copia. El reenvío individual sigue enviándose únicamente al firmante.

Las cinco plantillas deben existir en el catálogo de credenciales del ambiente. Los placeholders `[EMAIL]` y `[EMAILSOLICITANTE]` corresponden a los destinatarios de cada mensaje. Se conserva el modo best-effort de los flujos existentes; una aceptación SMTP no garantiza entrega y un fallo parcial no debe reprocesarse automáticamente.

## Reenvío de solicitud individual

`POST /api/equisigner/solicitud/{guid}/reenviar` recibe únicamente el GUID original en la ruta y requiere autenticación. No crea una solicitud ni cambia su vigencia: envía al correo registrado el enlace original, sin notificar a `EmailNotificantes`. Puede solicitarse cualquier día mientras la fecha y hora de Ecuador no superen `FechaVigencia`; no se impone un límite diario. La solicitud debe estar en estado `Guardado` o `Enviado`, con `SolicitudValida = 0`, y no debe tener resultados terminales ni intentos de firma registrados. Las solicitudes maestras no están admitidas; para detalles masivos existe `/api/equisigner/solicitud-detalle/{guid}/reenviar` con un contrato distinto.

La respuesta `200` incluye `solicitudId`, `enviado` y `fechaVigencia` y significa que SMTP aceptó el mensaje, no que haya sido entregado. Un GUID inexistente devuelve `404`; solicitud no reenviable, `400`; firma concurrente, `503`; y fallos de configuración o SMTP, `500`. Una pérdida de respuesta SMTP puede hacer incierta la entrega: revisar antes de reintentar para evitar correos duplicados. El bloqueo compartido con la firma individual requiere la migración `IntentoFirma`; no serializa operaciones de rechazo o anulación que no utilicen ese bloqueo.

## Iteración 2 — Crear Solicitud

Se agregó el módulo `src/Equisigner.Api/Features/Firmas/Solicitud/Crear/` para permitir la generación individual
 de una `Solicitud` (flujo de entrada), replicando la lógica de negocio pura del endpoint legacy
`Gestion/Solicitud/Generar` (`Modelos/Solicitud.cs::Generar`, sistema legacy de Equisigner):

El endpoint individual devuelve HTTP 200 con `{ "datos": { ... }, "codigo": 200,
"mensaje": "Éxito", "tokenFirma": null }`. Los identificadores `estadoId`, `entidadId`,
`subEntidadId`, `tipoId` y los de entidad y aplicación son numéricos legacy; los identificadores
internos de solicitud siguen siendo GUID. Sin subentidad se devuelve `subEntidadId: 0`. El endpoint
requiere que entidad y aplicación tengan `IdLegacy` válido y verifica esto antes de crear la solicitud.
Las propiedades nulas se incluyen para mantener la forma legacy. Las validaciones y errores de
negocio devuelven HTTP 200 con `codigo: 500` y `datos: null`; JSON malformado y errores no controlados
conservan sus respuestas HTTP de error. Los procesos masivos siguen utilizando el DTO interno con GUID.

La entidad y aplicación usan los datos disponibles en el catálogo destino. El ETL actual no copia
`textoRecordatorio`, `tramaSubidaGestorDocumental` ni `tramaDescargaGestorDocumental` de Entidad;
su fecha de creación corresponde a la migración y `entidad.estado` se devuelve como `null` porque
no está almacenado. La fecha de Aplicacion pierde el offset original. No se sincronizan ni inventan
valores para ajustar la respuesta.

- **`FechaVigencia` dinámica**: se calcula como `FechaIngreso + EntidadFirmaEntidad.MesesVigencia`
  de la entidad asociada (ya no es un campo de entrada del DTO).
- **`UrlFirma`**: se resuelve consultando `CatalogoCredencialEntidad` por el identificador
  `EQUISIGNERFIRMASIMPLE` y concatenando la URL base con el `Id` de la solicitud, igual que el
  legacy. Como prerrequisito, se sincronizaron en destino `EQUISIGNERFIRMASIMPLE` y
  `EQUISIGNERFIRMASIMPLEMASIVO` desde la base legacy (no formaban parte de las 11 credenciales
  `ECLISOFT*` sincronizadas en la Iteración 1).
- **Documentos asociados**: el DTO acepta `Archivo` (lista de PDF en Base64 en JSON, máximo
  10 archivos y 20 MB por archivo) o `ArchivoFormulario` (HTML). Se exige al menos uno.
  Cada PDF debe poder abrirse con PDFsharp y el HTML debe contener etiquetas y una etiqueta
  `html` o `body`, igual que las validaciones del legacy. Si llegan ambos campos, se validan
  ambos y se almacena solamente el PDF generado desde el formulario, para cualquier entidad.
  La validación y conversión se ejecutan antes de sincronizar el cliente o persistir datos;
  una conversión vacía, un Base64 inválido o un PDF generado ilegible detienen la operación.
  El manejador crea un `DocumentoEntidad` por cada PDF efectivo dentro de la misma transacción
  que la `Solicitud`, conservando el almacenamiento externo y la limpieza ante errores.
  Todos usan el nombre `Identificacion - ENTIDAD - yyyyMMddhhmmss+contador` (contador desde 1,
  fecha de Ecuador), extensión `.pdf` y tipo `application/pdf`.
- **`SignUuid`/`DocId`**: se siguen generando localmente como valores temporales (GUID), ya que no
  hay integración con Eclisoft en esta iteración.

## Implementado en esta iteración (continuación)

- **Integración con Cliente/microservicio externo** (equivalente a
  `modeloCliente.ConsultaMicroservicio` del legacy): `CrearSolicitudManejador` invoca
  `SincronizarClienteDesdeMicroservicioManejador.EjecutarAsync(...)` antes de crear la
  `Solicitud`. Este manejador ya resuelve la credencial `MICROSERVICIOSCONSULTARCLIENTE`,
  consulta el microservicio externo, hace fallback a la BD local si responde código `"500"`,
  y persiste/actualiza el `ClienteEntidad` vía `EditarClienteManejador` (patrón upsert). Esta
  llamada se ejecuta fuera de la transacción de `Solicitud`/`Documento`, ya que administra su
  propio `DbContext` y su propia persistencia de cliente.
- **Almacenamiento y firma**: las rutas relativas nuevas usan `/`; las existentes con `/` o
  `\` se resuelven con el separador del sistema operativo. Los archivos deben existir en el
  volumen compartido accesible desde todos los pods. Antes de llamar a ECLISOFT, tanto la firma
  individual como la de detalle requieren documentos y leen todos sus contenidos no vacíos.
  Una lectura fallida detiene el proceso y no crea una solicitud externa. Esta comprobación no
  garantiza idempotencia ante fallos o reintentos posteriores a la creación en ECLISOFT.
- **Reintento de firma ya registrada**: se consulta el registro `Firmado` más reciente para el
  GUID original y la misma identificación (y entidad o solicitud maestra, según corresponda).
  Si tiene `SignUuid` y todos sus documentos registrados pueden leerse, se devuelve el resultado
  existente sin llamar a ECLISOFT. Un registro firmado sin `SignUuid` o sin documentos legibles
  requiere revisión y no se vuelve a firmar. En registros históricos no es posible comprobar
  que se hayan registrado todos los documentos si no existe un recuento confiable.
- **Control de concurrencia y conciliación de firma**: la migración `IntentoFirma` crea
  `[Equisigner].[IntentoFirma]`; debe aplicarse antes de desplegar esta versión. Los dos
  endpoints usan un bloqueo de sesión de SQL Server por tipo y GUID de origen. Mientras una
  instancia procesa el mismo origen, otra recibe HTTP 503 y puede reintentar. Antes de crear
  la solicitud en ECLISOFT se registra una reserva única y permanente por tipo y origen; si
  la respuesta contiene un identificador válido, se guarda inmediatamente como `SignUuid`.
  La solicitud o detalle firmado, sus metadatos de documentos y el cierre del intento se
  confirman juntos en una transacción. No se mantiene una transacción abierta durante HTTP.
  Los archivos se guardan antes del commit; ante un fallo pueden quedar archivos huérfanos,
  que deben revisarse antes de eliminarlos, pues la confirmación SQL también puede ser incierta.
  Un intento sin resultado local verificable bloquea la repetición con HTTP 400 y requiere
  conciliación manual, incluso si la respuesta de ECLISOFT se perdió y `SignUuid` está vacío.
  El operador debe correlacionar el intento por `Tipo`, `GuidOrigen`, `ContextoId`,
  `Identificacion`, `FechaInicio` y `SignUuid`, consultar los registros locales y coordinar
  con ECLISOFT antes de decidir una recuperación. No borrar ni liberar automáticamente la
  reserva: sin consulta al proveedor no se puede demostrar que una firma no ocurrió. La
  protección solo cubre los procesos que usan estos endpoints y comparten la misma base;
  el legacy, otras rutas de firma y los efectos posteriores del worker no quedan protegidos.
- **Notificaciones** por correo al firmante y a `EmailNotificantes` (equivalente a
  `Notificaciones.EnviarCorreoElectronico(tipo: 1)` del legacy): nuevo módulo interno
  `src/Equisigner.Api/Features/Firmas/Notificaciones/EnviarNotificacionSolicitud/EnviarNotificacionSolicitudManejador.cs`,
  invocado por `CrearSolicitudManejador` después del `CommitAsync()` de la transacción, en modo
  best-effort (cualquier error se registra por log y nunca interrumpe la creación de la
  solicitud). Reutiliza `ICatalogoCredencialesQueryService` para resolver la plantilla HTML
  `PLANTILLACORREOELECTRONICOSOLICITUD` y las credenciales SMTP `ENVIOCORREOELECTRONICO`
  (ya sincronizadas en `[Equisigner].[CatalogoCredencial]` vía ETL), arma el cuerpo reemplazando
  los placeholders `[NOMBRECLIENTE]`, `[ENTIDAD]`, `[DETALLE]`, `[LINK]`, `[EMAIL]`,
  `[EMAILSOLICITANTE]` y `[USUARIO]`, y envía el correo vía `SmtpClient`.

- **Redirección** post-creación (equivalente a `modeloRedireccion.Solicitar`/`Enviar` del legacy,
  `Modelos/Redireccion.cs`): nuevo módulo interno
  `src/Equisigner.Api/Features/Firmas/Redireccion/EnviarRedireccionSolicitud/EnviarRedireccionSolicitudManejador.cs`,
  invocado por `CrearSolicitudManejador` después del `CommitAsync()` de la transacción (mismo punto
  que notificaciones), en modo best-effort. Resuelve la `AplicacionEntidad` asociada a la
  `EntidadFirmaEntidad` de la solicitud y ejecuta un `POST` a `Aplicacion.UrlRedireccion` con los
  parámetros `lookupkey`, `idAplicacion`, `outcome`, `idUnico` y `uniqueid`, replicando la lógica de
  selección de `idUnico` según `TipoDocumentoEnvio`.

- **Sub-sistemas CRM de redirección** (equivalente a `modeloRedireccion.Solicitar`/`SolicitarRechazo`
  y `ConexionExterna.Guardar`/`GuardarEstadoXxx` del legacy, `Modelos/Redireccion.cs` y
  `Modelos/ConexionExterna.cs`): nuevo módulo interno
  `src/Equisigner.Api/Features/Firmas/Redireccion/EnviarRedireccionCrm/EnviarRedireccionCrmManejador.cs`.
  Expone `EjecutarParaSolicitudAsync(dbContext, entidad, solicitud, estadoIdLegacy)`, que resuelve
  el `IdLegacy` de la `EntidadFirmaEntidad` vía `EntidadCorrelacionIdEntidad` (para respetar la
  exclusión `ConstantesLegacy.Parametros.IdExcepcion`, igual que el legacy), resuelve la
  `AplicacionEntidad` asociada y su `IdLegacy` vía `AplicacionCorrelacionIdEntidad`, parsea
  `Aplicacion.Metodos` (lista separada por coma) y despacha hacia los sub-sistemas configurados:
  `"1"` Formulario UAF (`INSERTARESTADOFORMULARIOUAF`), `"2"` Documentos Electrónicos
  (`INSERTARESTADODOCUMENTOSELECTRONICOS`), `"3"` Pólizas Electrónicas (`INSERTARESTADOPOLIZA`) y
  `"5"` Autorización de Débito (`INSERTARESTADOFORMULARIODEBITO`, vía `GET` con querystring, igual
  que el legacy). Cada sub-sistema se ejecuta en modo best-effort e independiente (try/catch por
  sub-sistema, igual que `ConexionExterna.Guardar`). Invocado por `CrearSolicitudManejador`
  (equivalente a `modeloRedireccion.Solicitar`, estado `Enviado`) y `RechazarSolicitudManejador`
  (equivalente a `modeloRedireccion.SolicitarRechazo`, estado `Rechazado`), en ambos casos después
  del callback HTTP simple de redirección. **Alcance limitado**: no se migra el método `"4"`
  (`NotificarGarantes`, vía Azure Service Bus) ni `EjecutarFiniquito` (fuera de `Aplicacion.Metodos`,
  disparadores específicos de Fianzas/Finiquito), ni `SolicitarExito`/`SolicitarFallida` (se
  invocan desde el flujo de firma exitosa/fallida, aún no implementado en este módulo). En
  `AnularSolicitudManejador`/`AnularGuid` el legacy **no** invoca el CRM (solo el callback HTTP
  simple), por lo que no se integró ahí.

- **Firma de solicitud (flujo síncrono ECLISOFT, con/sin OTP)** (equivalente a `Firma.FirmarSinOTP` del
  legacy, `Modelos/Firma.cs`): nuevo módulo
  `src/Equisigner.Api/Features/Firmas/Solicitud/FirmarSolicitud/`, con el cliente de infraestructura
  `IEclisoftClient`/`EclisoftClient` (`Infraestructura/`) que encapsula las 7 llamadas HTTP externas
  a ECLISOFT (Autenticar, CrearSolicitud, SubirDocumento, SubirImagen, GenerarOTP, FirmarDocumento,
  ConsultarDocumentoFirmado), y el manejador orquestador `FirmarSolicitudManejador` que replica el
  pipeline síncrono exacto del legacy: autentica -> crea la solicitud en ECLISOFT con los datos del
  `ClienteEntidad` -> sube cada `DocumentoEntidad` asociado -> genera y sube la imagen QR
  (`GenerarQrUtilitario`, usa `QRCoder`) -> genera OTP -> firma el documento -> consulta el/los
  documento(s) firmado(s). Cada credencial (`ECLISOFTAUTENTICACION(OTP)`, `ECLISOFTCREARSOLICITUD`,
  `ECLISOFTSUBIRDOCUMENTO`, `ECLISOFTSUBIRIMAGEN`, `ECLISOFTGENERAROTP`, `ECLISOFTFIRMARDOCUMENTO`,
  `ECLISOFTCONSULTARDOCUMENTOFIRMADO`) se resuelve desde el catálogo ya migrado. Expuesto en
  `POST /api/equisigner/solicitud/firmar`. Cualquier fallo en un paso intermedio detiene el flujo y
  lanza `ReglaNegocioException`, igual que el legacy.

- **Pre-firma asíncrona (PreFirmar/PreFirmarMasivos)** (equivalente a `Firma.PreFirmar` y
  `Firma.PreFirmarMasivos` del legacy): nuevo módulo `src/Equisigner.Api/Features/Firmas/Solicitud/PreFirmar/`,
  con el cliente de infraestructura `IColaPreFirmaClient`/`ColaPreFirmaClient` que encola el payload
  serializado en Azure Service Bus (`AmqpWebSockets`), y los manejadores `PreFirmarManejador` /
  `PreFirmarMasivosManejador` que resuelven las credenciales `CONEXIONCOLASAZURE` /
  `CONEXIONCOLASMASIVAAZURE` (cadena de conexión en `Token`, nombre de cola en `Usuario`), envían el
  mensaje y marcan `SolicitudValida = 1` en `SolicitudEntidad` / `SolicitudDetalleEntidad`
  respectivamente. Expuestos en `POST /api/equisigner/solicitud/pre-firmar` y
  `POST /api/equisigner/solicitud/pre-firmar-masivos` (responden `202 Accepted`).

- **Rechazo de solicitud** (equivalente a `Solicitud.Rechazar(ViewModels.RechazarDocumento)` del
  legacy, `Modelos/Solicitud.cs`): nuevo módulo `src/Equisigner.Api/Features/Firmas/Solicitud/RechazarSolicitud/`.
  El `RechazarSolicitudManejador` marca `SolicitudValida = 1` en la solicitud original (equivalente a
  `ActualizarSolicitudValida`), resuelve el `EstadoId` Guid de "Rechazado" vía
  `EstadoCorrelacionIdEntidad` (`IdLegacy = ConstantesLegacy.Estados.Rechazado`) y crea una **nueva solicitud hija** con ese estado,
  `IdDependiente` apuntando a la original, `MotivoRechazo` y `SolicitudValida = 0` — igual seminántica
  que el legacy (no se muta la solicitud original). Luego, en modo best-effort, envía la notificación
  de rechazo reutilizando `EnviarNotificacionSolicitudManejador` (ahora parametrizado por
  `IdentificadorPlantilla`, usando `PLANTILLACORREOELECTRONICORECHAZADO` en vez de la plantilla de
  creación) y ejecuta la redirección (`Resultado = "Rechazado"`) vía
  `EnviarRedireccionSolicitudManejador`. Expuesto en `POST /api/equisigner/solicitud/rechazar`.
  Recibe `guid`, `identificacion`, `email`, `celular`, `motivoRechazo` y uno o más identificadores
  de entidad: `entidad` numérico legacy, `entidadId` numérico (alias anterior) o `entidadGuid` Guid
  de destino. Todos los identificadores enviados deben corresponder a la entidad de la solicitud
  original. `subEntidadId` es opcional, numérico legacy; cero equivale a ausencia. El éxito retorna
  HTTP 200 con `{ datos, codigo: 200, mensaje: "Éxito", tokenFirma: null }`, donde `datos` contiene la
  solicitud hija, `estadoId: 5`, identificadores legacy, `tipoId: null` y `idDependiente` original.
  Este sobre reemplaza la respuesta directa anterior. Como en generación, los errores de validación
  o negocio retornan HTTP 200 con `codigo: 500` y `datos: null`; JSON inválido retorna HTTP 400 y
  errores inesperados HTTP 500. Los campos no migrados de entidad siguen siendo null y sus fechas
  son las disponibles en destino. La confirmación del rechazo no garantiza la entrega del correo o
  de los callbacks, que son best-effort.

  **Solicitud masiva**: `guid` también puede ser el de un `SolicitudDetalle` (enlace
  `/Firma/Individual/Documento`); se busca ahí cuando no existe en `Solicitud`. Se marca
  `SolicitudValida = 1` en el detalle y se crea un nuevo `SolicitudDetalle` Rechazado con el mismo
  `SolicitudId` y `Orden`, e `IdDependiente` apuntando al original; no se crea ninguna `Solicitud`. La
  entidad que se valida es la de la solicitud maestra. Si el detalle ya fue firmado o rechazado
  responde `codigo: 500`. La cadena de firma se detiene: no se notifica al siguiente firmante ni se
  anulan la maestra ni los demás detalles (igual que el legacy). Diferencia con el legacy: este
  guardaba el rechazo en `Solicitud` y dejaba habilitado el enlace del detalle.

- **Anulación de solicitud** (equivalente a `Solicitud.Anular(identificacion, entidadId)` y
  `Solicitud.AnularGuid(guid)` del legacy): nuevo módulo
  `src/Equisigner.Api/Features/Firmas/Solicitud/AnularSolicitud/`. El `AnularSolicitudManejador` expone dos
  operaciones que comparten la lógica de creación de la solicitud hija: `EjecutarAsync` (busca la
  última solicitud vigente por `Identificacion`+`EntidadId` ordenando por `FechaVigencia desc`, sin
  marcar `SolicitudValida` en la original — igual que el legacy `Anular`) y `EjecutarPorGuidAsync`
  (busca por `Id` exacto y sí marca `SolicitudValida = 1` en la original, igual que `AnularGuid`).
  Ambas resuelven el `EstadoId` Guid de "Cancelado" vía `EstadoCorrelacionIdEntidad` (`IdLegacy = ConstantesLegacy.Estados.Cancelado`),
  crean la solicitud hija con `Email`/`Celular`/`MotivoRechazo` vacíos y `SolicitudValida = 1`, y
  ejecutan la redirección (`Resultado = "Cancelado"`). **No envía notificación** (igual que el
  legacy). Expuesto en `POST /api/equisigner/solicitud/anular?identificacion=&entidadId=&subEntidadId=` y
  `POST /api/equisigner/solicitud/anular/guid?guid=`. Contrato legacy: parametros por query, respuesta con sobre `{codigo,mensaje,datos}` y HTTP 200 (errores logicos con codigo 500); `datos` replica la entidad `Solicitud` legacy.

- **Despacho CRM en firma exitosa** (equivalente a `Redireccion.SolicitarExito`/`ConexionExterna.Guardar`
  del legacy) y **eventos especiales de Fianzas/Finiquito** (`NotificarGarantes`/`EjecutarFiniquito`,
  disparadores fuera de `Aplicacion.Metodos`): nuevo módulo
  `src/Equisigner.Api/Features/Firmas/Redireccion/EnviarNotificacionCrmEventos/` con
  `EnviarNotificacionCrmEventosManejador`, que expone `NotificarGarantesAsync(identificacion)`
  (reutiliza `IColaPreFirmaClient` y la credencial `CONEXIONCOLASAZURENOTIFICARGARANTES` para enviar
  el mensaje `{"identificacion":"..."}` a Azure Service Bus, igual que el legacy) y
  `EjecutarFiniquitoAsync(codigo)` (resuelve la credencial `EJECUTARFINIQUITO`, reemplaza `[ID]` en
  la URL y ejecuta un `GET` vía `IHttpClientFactory`). Ambos métodos son best-effort (loguean con
  `ILogger` y no interrumpen el flujo principal). `FirmarSolicitudManejador` invoca, tras una firma
  exitosa, `EnviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(..., ConstantesLegacy.Estados.Firmado)`
     y, según el `IdLegacy` de la `EntidadCorrelacionesId` resuelta, dispara `NotificarGarantesAsync`
     (Fianzas) o `EjecutarFiniquitoAsync` (Finiquito).

  - **Despacho CRM en firma fallida** (equivalente a `Redireccion.SolicitarFallida` y
    `Solicitud.Fallida(ViewModels.ErrorFirma)` del legacy): nuevo módulo
    `src/Equisigner.Api/Features/Firmas/Solicitud/FallarSolicitud/`. El `FallarSolicitudManejador` busca la
    solicitud original por `Guid`, la marca `SolicitudValida = 1` (igual que el legacy), resuelve el
    `EstadoId` Guid de "Fallido" vía `EstadoCorrelacionIdEntidad` (`IdLegacy =
    ConstantesLegacy.Estados.Fallido`) y crea una **nueva solicitud hija** con `IdDependiente`
    apuntando a la original, `MotivoRechazo = Error` y `SolicitudValida = 1`. Luego, en modo
    best-effort, despacha `EnviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(...,
    ConstantesLegacy.Estados.Fallido)` (equivalente a `modeloRedireccion.SolicitarFallida`) y
    registra un **reproceso** mediante `RegistrarReprocesoManejador` (equivalente a
    `modeloReprocesos.Guardar(datos)`, ver seccion "Reproceso de solicitudes fallidas" a
    continuacion). No envia notificacion de correo (igual que el legacy). Expuesto en
    `POST /api/equisigner/solicitud/fallar`.

  - **Reproceso de solicitudes fallidas** (equivalente a `Modelos/Reprocesos.cs` del legacy,
    `Entidades/Reproceso.cs` y `Controllers/ReprocesosController.cs`): nuevo modulo
    `src/Equisigner.Api/Features/Firmas/Solicitud/Reproceso/`, con PK `Guid` nativa (no requiere tabla de
    correlacion, igual patron que `SolicitudEntidad`). No se migra la tabla `ReprocesoDetalle` del
    legacy (historial de cambios de estado, sin logica de negocio asociada, que en PRD crecia sin
    control): se reemplaza por logging estructurado (`ILogger`) en `RegistrarReprocesoManejador` y
    `EjecutarReprocesosManejador`, que deja la misma trazabilidad de cambios de estado sin persistir
    una tabla de auditoria adicional.
    - `ReprocesoEntidad` (tabla `Equisigner.Reproceso`): `SolicitudIdDependiente`, `EstadoId`
      (FK a `Estado`), `EntidadId` (FK a `Entidad`), `Identificacion`, `Email`, `Mensaje`, `Trama`,
      `Fecha`, auditoria via `IAuditable`.
    - `RegistrarReprocesoManejador` (`Reproceso/RegistrarReproceso/`): equivalente a
      `Reprocesos.Guardar(ErrorFirma datos)`. Registra un reproceso con `EstadoId` resuelto a
      "Reprocesar" (`ConstantesLegacy.Estados.Reprocesar`) via `EstadoCorrelacionesId`. Se invoca
      desde `FallarSolicitudManejador` en modo best-effort (un fallo al registrar el reproceso no
      revierte ni interrumpe la firma fallida ya confirmada). No tiene endpoint HTTP propio (uso
      interno, igual que el legacy no expone `Guardar` directamente).
    - `EjecutarReprocesosManejador` (`Reproceso/EjecutarReprocesos/`): equivalente a
      `Reprocesos.Ejecutar()`. Busca todos los reprocesos con `EstadoId = Reprocesar`, reenvia cada
      uno (serializado a JSON) a Azure Service Bus usando la credencial
      `CONEXIONCOLASAZUREREPROCESOFIRMA` (mismo patron que `IColaPreFirmaClient`/`ColaPreFirmaClient`
      de `PreFirmar`) y actualiza el estado a `ReprocesadoEnviado` tras el envio exitoso. Cada
      registro se procesa de forma independiente: un fallo individual no detiene el lote ni revierte
      los envios ya confirmados. Cada envio exitoso y cada fallo se registran con `ILogger`
      (reemplazo de `ReprocesoDetalle`). Expuesto en `POST /api/equisigner/solicitud/reprocesos/ejecutar`
      (equivalente a la ruta legacy `Gestion/Reprocesos/Ejecutar`).

  - **Descarga del binario de Documento** (equivalente a `Documento.Descargar(guid)` del legacy,
    `Modelos/Documento.cs`, y su controlador `Gestion/Documento/Descargar`): nuevo módulo
    `src/Equisigner.Api/Features/Firmas/Solicitud/Documento/DescargarDocumento/`. El `DescargarDocumentoManejador`
    busca el `DocumentoEntidad` por `Id`. Si la `SolicitudEntidad` asociada esta en estado `Firmado`
    y la `EntidadFirmaEntidad.TramaDescargaGestorDocumental` esta configurada, intenta primero la
    descarga desde el **Gestor Documental externo** (equivalente a
    `modeloGestorDocumental.DescargarDocumento`/`DescargarDocumentoAlterno`): REST estandar
    (credencial `DESCARGARDOCUMENTOGESTORDOCUMENTAL`, reemplazo de placeholders `[CLASE]`,
    `[SUBCLASE]`, `[TIPO_DOCUMENTO_IDENTIDAD]`, `[NOMBRE_ARCHIVO]` en la trama) para el resto de
    entidades, o SOAP alterno (credencial `DESCARGARDOCUMENTOGESTORDOCUMENTALALTERNO`, placeholder
    `[NOMBRE_ARCHIVO]`, parseo del XML `GetFileFianzasResult`) para la entidad Fianzas — aislado en
    `IGestorDocumentalDescargaClient`/`GestorDocumentalDescargaClient`
    (`src/Equisigner.Api/Features/Firmas/Solicitud/Documento/DescargarDocumento/Infraestructura/`). Si la
    integracion externa falla, no aplica (no firmado, sin trama) o no retorna contenido, cae en modo
    best-effort a la rama de respaldo local (`Base64`, `varbinary(max)`, equivalente a
    `VerificarBase64`/`Buscar`). Expuesto en `GET /api/equisigner/documento/{id}/descargar`, responde
    `200` con el archivo (`Results.File`, `application/octet-stream`) o `404` si no existe o no tiene
    binario en ninguna de las dos fuentes.

  - **Variantes `GenerarMaestra` / `GenerarSolicitudMasiva`** (equivalentes a
    `Solicitud.GenerarMaestra(ViewModels.GenerarFirma)` y
    `Solicitud.GenerarMasivo(List<ViewModels.GenerarFirma>)` del legacy, `Modelos/Solicitud.cs`):
    - `CrearSolicitudMaestra` (`src/Equisigner.Api/Features/Firmas/Solicitud/CrearSolicitudMaestra/`): genera
      una solicitud "maestra" con `Identificacion` autogenerada (prefijo
      `ConstantesLegacy.Parametros.Solicitud` + conteo de solicitudes existentes, en vez de recibir
      la identificacion del cliente), `TipoId = Maestra` e `IdDependiente` apuntando a si misma.
      No dispara notificacion ni redireccion (igual que el legacy). Expuesto en
      `POST /api/equisigner/solicitud/maestra`.
    - `CrearSolicitudMasiva` (`src/Equisigner.Api/Features/Firmas/Solicitud/CrearSolicitudMasiva/`): procesa un
      lote de solicitudes delegando cada elemento en el flujo de creacion individual
      (`CrearSolicitudManejador`), reportando exito/fallo por cada item sin abortar el lote
      completo. Reemplaza el control de lotes de 10 + concurrencia de 5 + `Task.Delay` del legacy
      por un `SemaphoreSlim` de concurrencia 5 (procesamiento async/await nativo, sin pausas
      artificiales entre grupos). Expuesto en `POST /api/equisigner/solicitud/masiva`.

  - **Formularios HTML** (equivalente al control `tieneArchivoFormulario` del método actual
    `Modelos/Solicitud.cs::Generar`): `ArchivoFormulario` se admite para cualquier entidad,
    sin una lista de entidades especiales ni obligatoriedad de HTML por entidad. Cuando llega
    contenido no vacío, reemplaza los PDF recibidos después de validar ambos campos, y genera
    un único PDF mediante `IHtmlToPdfClient`/`HtmlToPdfClient`
    (`src/Equisigner.Api/Features/Firmas/Solicitud/Crear/Infraestructura/`), que llama a Gotenberg
    (`HttpClient` nombrado "Gotenberg", endpoint `/forms/chromium/convert/html`,
    configurable vía `GotenbergUrl` con el mismo default del legacy). El PDF convertido se
    valida antes de persistirse y usa el mismo armado de metadatos que los PDF recibidos.

- **Firma certificada / Onboarding** (equivalente a `Modelos/Solicitud.cs::GenerarAcreditada` +
  `Modelos/Firma.cs::AutenticarOnboarding`/`CrearSolicitudOnboarding` del legacy, endpoint legacy
  `POST Acreditada/Generar`): nuevo modulo `src/Equisigner.Api/Features/Firmas/Solicitud/CrearSolicitudAcreditada/`.
  El `CrearSolicitudAcreditadaManejador` sincroniza el cliente via microservicio (igual que
  `CrearSolicitud`), autentica contra ECLISOFT Onboarding con la credencial
  `ECLISOFTAUTENTICACIONONBOARDING`, y sube el **unico** documento requerido (a diferencia de
  `CrearSolicitud`, que acepta hasta 10) junto con los datos completos del cliente (nombres,
  apellidos, provincia, ciudad, direccion, celular, email) a la credencial
  `ECLISOFTGENERARFIRMAONBOARDING`, replicando el payload multipart exacto del legacy
  `SolicitudREST.PostFormDataFileOnboarding` (campos `nui`, `givenName`, `secondName`, `surname1`,
  `surname2`, `country`, `province`, `city`, `address`, `email`, `phoneNumber`, `reason`, y el
  archivo `file` nombrado `<identificacion>.pdf`). Se agrego el metodo
  `SubirDocumentoOnboardingAsync` a `IEclisoftClient`/`EclisoftClient`
  (`src/Equisigner.Api/Features/Firmas/Solicitud/FirmarSolicitud/Infraestructura/`) para esta integracion. La
  `SolicitudEntidad` resultante usa `EstadoId = Enviado`, `IdDependiente` apuntando a si misma,
  `SignUuid = requestId` y `UrlFirma = url`, ambos devueltos por ECLISOFT Onboarding. Si
  `EnvioLink == 1`, se envia notificacion por correo en modo best-effort reutilizando
  `EnviarNotificacionSolicitudManejador` (igual patron que `CrearSolicitud`). Expuesto en
  `POST /api/equisigner/solicitud/acreditada`.

  ## Pendiente (proximas iteraciones)

  - Worker/consumer que procese los mensajes encolados por PreFirmar/PreFirmarMasivos del lado de
  Service Bus (esta iteracion solo migra el productor/encolador, igual alcance acordado).
- Decision de seguridad pendiente sobre `Certificado` (Fase 7),
  de la cual depende parte del flujo de firma.

## Webhook de confirmación de firma (Smart Insurance Hub, 2026-12)

El sistema que crea la solicitud puede indicar un webhook al que EquiSigner avisa, **una sola vez por solicitud**, cuando la firma se completa. Es opcional: sin él, todo funciona como antes. Código en `src/Equisigner.Api/Features/Firmas/Solicitud/WebhookConfirmacionFirma/`.

### Estado

| Fase | Contenido | Estado |
|------|-----------|--------|
| B1 | DTO `WebhookConfirmacionFirmaDto` + `CabecerasWebhookDto` en `CrearSolicitudSolicitudDto` | Hecho |
| B2 | `WebhookConfirmacionFirmaValidador` (aplicado desde `CrearSolicitudValidador`) | Hecho |
| B3 | Columnas en `Solicitud`, tabla `WebhookEnvio`, migración `AgregarWebhookConfirmacionFirma` | Hecho (aplicada en dev) |
| B4 | Crear: guardar el webhook en el registro Guardado | Pendiente |
| B5 | Cliente HTTP (HMAC, timeout, reintentos, verificación de IP resuelta) | Pendiente |
| B6 | Observador en Firmar (`IObservadorSolicitudFirmada`) + historial en `WebhookEnvio` | Pendiente |
| B7 | Corrección de nombres de documentos firmados en LEMFiles | Pendiente |
| B8 | Pruebas MSTest | Pendiente |

### Contrato de entrada (`POST /api/equisigner/solicitud/`)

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

`PermitirHostsInternos`: `false` en `appsettings.json` (QA/PRD, y por defecto), `true` en `appsettings.Development.json`.

### Persistencia (migración `20261202163845_AgregarWebhookConfirmacionFirma`)

Por decisión del negocio **nada se cifra**: la configuración y el historial quedan legibles en la BD para revisar cualquier novedad.

`Equisigner.Solicitud` (solo se llenan en el registro Guardado; en Firmado/Rechazado quedan NULL):

| Columna | Tipo | Contenido |
|---------|------|-----------|
| `WebhookUrl` | `nvarchar(2000) NULL` | URL del webhook |
| `WebhookConfiguracion` | `nvarchar(max) NULL` | JSON con autenticación, secret, eventos, referencia externa y cabeceras |
| `FechaEnvioWebhook` | `datetime2 NULL` | Fecha de la entrega exitosa; evita enviar dos veces |

`Equisigner.WebhookEnvio` (un registro por intento; índices por `SolicitudId` e `IdEvento`): `Id`, `SolicitudId` (registro Guardado), `SolicitudFirmadaId`, `IdEvento` (igual en todos los reintentos, viaja en `X-Webhook-Id`), `Evento`, `Intento`, `Url`, `CabecerasEnviadas` (JSON completo), `CuerpoEnviado`, `FechaIntento`, `DuracionMs`, `CodigoHttp`, `Exitoso`, `Error`, `RespuestaCuerpo` (≤ 4000), `Origen` (`Automatico` | `Manual`).

Los logs del back solo van a la consola del contenedor; `WebhookEnvio` es la fuente para soporte:

```sql
SELECT Intento, FechaIntento, CodigoHttp, Exitoso, DuracionMs, Error, Url, CuerpoEnviado, RespuestaCuerpo
FROM Equisigner.WebhookEnvio WHERE SolicitudId = '<guid>' ORDER BY FechaIntento;
```

Aplicación de la migración: en dev se aplicó con `dotnet ef database update --context BddEquisignerContext` (ambiente `dev`). Para QA/PRD se genera el script idempotente:

```bash
dotnet ef migrations script 20261126153937_IntentoFirma AgregarWebhookConfirmacionFirma --context BddEquisignerContext --idempotent
```

## Punto de extension: observadores de solicitud firmada

`FirmarSolicitudManejador` (`POST /api/equisigner/solicitud/firmar`) notifica a todas las implementaciones registradas de `IObservadorSolicitudFirmada` (`FirmarSolicitud/IObservadorSolicitudFirmada.cs`) con un `SolicitudFirmadaEvento(SolicitudOriginalId, SolicitudFirmadaId, EntidadId, EsReintento)`:

- **Flujo normal** (ETAPA 5): despues de las etapas 0 a 4, con `EsReintento = false`.
- **Salida temprana** (la solicitud ya estaba firmada): antes del `return`, con `EsReintento = true`. Volver a llamar a `/firmar` sirve para reintentar lo que haga un observador.

Es **best-effort**: cada observador se ejecuta en su propio `try/catch`, sus errores solo se registran (`LogError` con el tipo del observador y los dos Ids) y no cambian la respuesta de la firma. Se invoca con `CancellationToken.None`. Las implementaciones deben ser **idempotentes**, porque el mismo evento puede llegar varias veces. `FirmarSolicitudDetalleManejador` (firma maestra/detalle) no notifica observadores.

Implementaciones actuales: `ObservadorSalidaFirmaMasiva` (Firma Masiva: copia el PDF firmado a la carpeta OUT; ver `src/Equisigner.Api/Features/FirmaMasiva/Envios/EnviosImplementacion.md`).

## Compatibilidad legacy adicional

- **Ultimo estado por identificacion** (GET /api/equisigner/solicitud/ultimo-estado?identificacion=...&entidad=...&subEntidad=...): devuelve `datos`, `codigo`, `mensaje` y `tokenFirma`, incluyendo campos nulos. `solicitud.estado` incluye estado activo y fecha disponibles; `entidad.aplicacionId` usa el IdLegacy de la aplicacion o null si no existe. El id del cliente es Guid, y los estados de entidad y cliente se devuelven null porque no se migraron. Las fechas de entidad y cliente son las de creacion en destino y pueden corresponder a la migracion; la fecha del estado tambien es la disponible en destino. Los campos no seleccionados por la consulta legacy permanecen null. No cambia la busqueda de documentos: solo se leen los registros de la solicitud desde carpeta compartida o Base64 en destino, sin consultar gestor documental ni proveedor de firma.
- **Buscar solicitud unica** (GET /api/equisigner/solicitud/buscar/unico?guid=): modulo src/Equisigner.Api/Features/Firmas/Solicitud/BuscarSolicitudUnica/. Respuesta con sobre legacy; datos.documentos es List<string> con los PDF en Base64.
- **Certificado por acronimo**: adaptado al sobre legacy (ver CertificadoImplementacion.md).
- **ActualizarSolicitudValida(guid)**: FirmarSolicitudManejador marca SolicitudValida = 1 en la solicitud raiz (Id == guid) tras la firma exitosa y antes de crear la nueva solicitud; AnularPorGuid tambien la marca. Rechazar y Fallar ya lo hacian. Anular por identificacion no lo hace (igual que el legacy). Pendiente: equivalentes de FirmarOTP y FirmarReproceso, no migrados.
