# Dependencias externas y configuración

La configuración se divide en dos orígenes:

1. **Archivos/variables de entorno de la aplicación** (`appsettings*.json`, user-secrets, variables `Seccion__Clave`): infraestructura propia (base de datos, carpetas, Gotenberg, Hangfire...).
2. **Tabla `Equisigner.CatalogoCredencial`** (gestionada por `/api/equisigner/catalogo-credencial`): URL, tokens, usuario/contraseña y plantillas HTML de las integraciones de negocio
   (Eclisoft, gestor documental, SMTP, colas, CRM, microservicio de clientes). Cada fila se identifica por `Identificador`. **Se guardan en texto plano** (ver `DECISIONES.md` D-07).

Legenda: `[S]` = secreto (user-secrets / variable de entorno / gestor de secretos; nunca en el repositorio).

## 1. SQL Server (obligatorio para operar)

| Clave | Uso |
|---|---|
| `ConnectionStrings:WebApiDatabase` `[S]` | Base de datos del producto (esquema `Equisigner`) y almacenamiento de Hangfire (esquema `HangFire`, lo crea Hangfire). En Development apunta a LocalDB sin credenciales. |

## 2. Hangfire (Firma Masiva)

| Clave | Valor |
|---|---|
| `Hangfire:Almacenamiento` | `SqlServer` (por defecto; usa `WebApiDatabase`) o `InMemory` (solo desarrollo/pruebas; se pierden los trabajos al reiniciar). |
| `Hangfire:Colas` | Por defecto `["firma_masiva","default"]`. |

Compatibilidad de datos fijada en `Version_170`. Con varias instancias compartiendo el almacenamiento, todas deben desplegar la misma versión del código (los trabajos se serializan con el nombre de tipo).

## 3. Almacén de documentos (carpeta compartida)

| Clave | Uso |
|---|---|
| `AlmacenDocumentos:RutaRaiz` (obligatoria) | Carpeta/UNC donde se guarda el binario de los documentos de las solicitudes (`Documento`). La identidad del proceso necesita lectura/escritura. La tabla `Documento` solo guarda la ruta, el tamaño y el hash. |

## 4. Firma Masiva (carpetas de entrada/salida)

| Clave | Uso |
|---|---|
| `FIRMA_MASIVA:Raiz` / `FIRMA_MASIVA:Raiz_linux` | Raíz de archivos según el sistema operativo; las rutas de entrada/salida por entidad (`ConfiguracionFirmaMasiva.RutaEntrada/RutaSalida`, tabla en BD) son relativas a esta raíz y no pueden salirse de ella. |
| `FIRMA_MASIVA:MaxFilasExcel` | Máximo de filas del Excel (por defecto 5000). Lectura con ClosedXML. |

## 5. Gotenberg (HTML a PDF)

| Clave | Uso |
|---|---|
| `Gotenberg:Url` (obligatoria) | URL base. Se llama a `POST /forms/chromium/convert/html`. Usado al crear solicitudes (contenido HTML) y por `POST /api/varios/html-to-pdf`. |

## 6. Webhook de confirmación de firma (saliente)

Sección `WEBHOOK_CONFIRMACION_FIRMA`: `PermitirHostsInternos` (false en QA/PRD; true solo en desarrollo para receptores locales; mitiga SSRF), `MaxIntentos` (1-5, def. 3),
`TimeoutSegundos` (1-30, def. 10), `EsperaBaseMilisegundos` (def. 1000, backoff x2). La URL, el secreto/ApiKey y los eventos de cada webhook viajan en la solicitud de creación
(se guardan en `Solicitud`/`WebhookEnvio`). El destino de producción conocido es Smart Insurance Hub (contrato del payload pendiente de confirmar).

## 7. Integraciones definidas en `CatalogoCredencial` (por `Identificador`)

| Integración | Identificadores | Campos usados |
|---|---|---|
| **Eclisoft** (proveedor de firma) | `ECLISOFTAUTENTICACION`, `ECLISOFTAUTENTICACIONOTP`, `ECLISOFTCREARSOLICITUD`, `ECLISOFTSUBIRDOCUMENTO`, `ECLISOFTSUBIRIMAGEN`, `ECLISOFTGENERAROTP`, `ECLISOFTFIRMARDOCUMENTO`, `ECLISOFTCONSULTARDOCUMENTOFIRMADO`, `ECLISOFTGENERARFIRMAONBOARDING`, `FIRMARDOCUMENTOQR`, `EQUISIGNERFIRMASIMPLE`, `EQUISIGNERFIRMASIMPLEMASIVO` | `Url`, `Usuario`, `Contrasena`, `Token`, `Token2`, `Otp` |
| **Correo (SMTP)** | Sección `Smtp` de configuración (Resend por defecto; `Contrasena` = API key `[S]`). Si no está completa, se usa la credencial `ENVIOCORREOELECTRONICO` como respaldo. Plantillas en el catálogo: `PLANTILLACORREOELECTRONICOSOLICITUD`, `...FIRMADO`, `...RECHAZADO`, `...NOTIFICANTES`, `...NOTIFICANTESEXITO` | Respaldo: `Url` = host, `Token` = puerto (587 si no es numérico), `Usuario`/`Contrasena`, `Otp` = remitente; `PlantillaHtml` en las plantillas. Ver `PRUEBA_FIRMA_LOCAL.md` |
| **Microservicio de clientes** | `MICROSERVICIOSCONSULTARCLIENTE` (opcional: si falta o no responde, la sincronización de clientes usa los datos locales o recibidos y registra un aviso) | `Url`, `Token` |
| **Gestor documental** | `SUBIRDOCUMENTOGESTORDOCUMENTAL`, `DESCARGARDOCUMENTOGESTORDOCUMENTAL`, `DESCARGARDOCUMENTOGESTORDOCUMENTALALTERNO` (+ tramas en `Entidad.TramaSubida/DescargaGestorDocumental`) | `Url`, `Token`, `Token2` |
| **Azure Service Bus** (colas) | `CONEXIONCOLASAZURE`, `CONEXIONCOLASMASIVAAZURE`, `CONEXIONCOLASAZUREREPROCESOFIRMA`, `CONEXIONCOLASAZURENOTIFICARGARANTES` | `Token` = cadena de conexión de Service Bus `[S]`, `Usuario` = nombre de la cola |
| **CRM y servicios satélite** (eventos de firma) | `INSERTARESTADOPOLIZA`, `INSERTARESTADODOCUMENTOSELECTRONICOS`, `INSERTARESTADOFORMULARIOUAF`, `INSERTARESTADOFORMULARIOPROVEEDORMDM`, `SUBIRGESTORDOCUMENTALEPOWER`, `EJECUTARFINIQUITO`, `CONSULTAINFORMACIONPOLIZA`, `CONSULTAINFORMACIONPOLIZAVIDA`, `CONSULTAINFORMACIONFINIQUITO` | `Url`, `Token` |
| **Redirecciones por aplicación** | tabla `Aplicacion` (`UrlRedireccion`, `Metodos`, `CodigoIntegracion`) | HTTP simple al terminar una solicitud; `Metodos` selecciona los despachos CRM; `CodigoIntegracion` es el id de aplicación que reciben los sistemas externos |

Si falta una credencial, el flujo que la necesita falla con un mensaje explícito (los envíos "best-effort" —notificaciones, redirecciones, CRM— registran el error y no interrumpen la operación principal).
El worker consumidor de Service Bus (procesa `pre-firmar`) **no forma parte** de este proyecto.

## 8. Parámetros de la API (y página pública de firma)

| Clave | Uso |
|---|---|
| `Firma:UrlBasePaginaFirma` | URL base de la página pública de firma (p. ej. `https://firma.ejemplo.com/firmar/`). Si se informa, el enlace de las solicitudes individuales nuevas es `{base}{id}`; vacía = se usa la `Url` de la credencial `EQUISIGNERFIRMASIMPLE` + id. Solo afecta a `POST /solicitud`. |
| `Cors:OrigenesPermitidos` | Lista de orígenes permitidos (Development: `http://localhost:4200`). Vacío = ninguno. |
| `Swagger:Habilitado` | Publica `/swagger` (por defecto `true`). |
| `Limites:MaxTamanoCuerpoBytes` | Tamaño máximo de petición/multipart (def. 200 MB; PDFs y Excel de carga masiva). |
| `Logging:*` | Niveles de log estándar. |

## Variables de entorno equivalentes (ejemplos)

```
ConnectionStrings__WebApiDatabase=...
AlmacenDocumentos__RutaRaiz=/mnt/documentos
FIRMA_MASIVA__Raiz_linux=/mnt/firma-masiva
Gotenberg__Url=http://gotenberg:3000
Cors__OrigenesPermitidos__0=https://portal.ejemplo.com
Hangfire__Almacenamiento=SqlServer
```
