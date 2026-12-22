# Funcionalidades

Resumen de lo que expone la API: **75 rutas** bajo `/api`, `GET /health` y la fachada `/Gestion/*` (25 endpoints, ver [`GESTION.md`](GESTION.md)).
Sin autenticación por ahora (`DECISIONES.md` D-03). Los endpoints nativos devuelven el DTO directamente, usan identificadores `Guid` y reportan los errores con su código HTTP (400/404/503; ver D-14 y D-28).

## Endpoints

Tabla generada desde los puntos de entrada del código (`Features/**/*PuntoEntrada.cs`); el detalle de cada contrato está en Swagger (`/swagger`).

| Verbo | Ruta | Resumen |
|---|---|---|
| GET | `/api/equisigner/aplicacion` | Obtiene el catálogo de aplicaciones activas de Equisigner. |
| DELETE | `/api/equisigner/catalogo-credencial/{id}` | Elimina (borrado lógico) una credencial de integración externa. |
| GET | `/api/equisigner/catalogo-credencial/{id}` | Obtiene una credencial de integración externa por su Id. |
| PUT | `/api/equisigner/catalogo-credencial/{id}` | Edita una credencial de integración externa existente. |
| GET | `/api/equisigner/catalogo-credencial` | Lista todas las credenciales de integración externa no eliminadas. |
| POST | `/api/equisigner/catalogo-credencial` | Crea una nueva credencial de integración externa. |
| DELETE | `/api/equisigner/certificado/{id}` | Elimina (borrado lógico) un certificado digital. |
| GET | `/api/equisigner/certificado/{id}` | Obtiene un certificado digital por su Id. |
| PUT | `/api/equisigner/certificado/{id}` | Edita un certificado digital existente. |
| GET | `/api/equisigner/certificado/por-acronimo` | Obtiene el certificado digital activo por acrónimo. |
| GET | `/api/equisigner/certificado` | Lista todos los certificados digitales no eliminados. |
| POST | `/api/equisigner/certificado` | Crea un nuevo certificado digital. |
| GET | `/api/equisigner/cliente/{identificacion}` | Obtiene un cliente del catalogo Equisigner por su identificacion. |
| POST | `/api/equisigner/cliente/sincronizar-microservicio` | Consulta el microservicio externo de clientes y sincroniza el resultado localmente. |
| GET | `/api/equisigner/cliente` | Obtiene el catalogo completo de clientes (Equisigner). |
| PUT | `/api/equisigner/cliente` | Crea o actualiza un cliente por Identificacion. |
| GET | `/api/equisigner/documento/{id}/descargar` | Descarga el binario de un Documento. |
| GET | `/api/equisigner/documento` | Lista los metadatos de los documentos asociados a una Solicitud. |
| POST | `/api/equisigner/eclisoft/autenticar` | Autentica contra ECLISOFT y retorna el id_token. |
| POST | `/api/equisigner/eclisoft/consultar-documento-firmado` | Consulta los documentos firmados en ECLISOFT para la lista de ids indicada. |
| POST | `/api/equisigner/eclisoft/crear-solicitud` | Crea la solicitud de firma en ECLISOFT. |
| POST | `/api/equisigner/eclisoft/firmar` | Ejecuta la firma del documento en ECLISOFT con el OTP y las posiciones de firma indicadas. |
| POST | `/api/equisigner/eclisoft/generar-otp` | Solicita a ECLISOFT la generacion del OTP para la solicitud identificada por signuuid. |
| POST | `/api/equisigner/eclisoft/subir-documento` | Sube un documento a la solicitud ECLISOFT identificada por signuuid. |
| POST | `/api/equisigner/eclisoft/subir-imagen` | Genera el QR local y lo sube a la solicitud ECLISOFT identificada por signuuid. |
| GET | `/api/equisigner/entidad` | Obtiene el catalogo completo de configuraciones de entidad de firma (Equisigner). |
| GET | `/api/equisigner/estado` | Obtiene el catálogo completo de estados (Equisigner). |
| GET | `/api/equisigner/firma-publica/{id}/documentos/{documentoId}` | PDF de un documento de la solicitud (en línea, o como descarga con ?descargar=true). |
| POST | `/api/equisigner/firma-publica/{id}/firmar` | Firma la solicitud del enlace. 400 si no es firmable o falta aceptación/OTP, 404 si no existe, 503 si hay una firma en curso. |
| POST | `/api/equisigner/firma-publica/{id}/rechazar` | Rechaza la solicitud del enlace indicando el motivo (máx. 300 caracteres). |
| GET | `/api/equisigner/firma-publica/{id}` | Estado y datos mínimos (enmascarados) de la solicitud para la página pública de firma. |
| GET | `/api/equisigner/menu` | Obtiene el catalogo completo de opciones de menu del portal administrativo (Equisigner). |
| POST | `/api/equisigner/solicitud/{guid}/reenviar` | Reenvia al correo registrado el enlace de una solicitud individual pendiente y vigente. |
| GET | `/api/equisigner/solicitud/{id}` | Obtiene el detalle completo de una solicitud de firma por su Id. |
| POST | `/api/equisigner/solicitud/acreditada` | Genera una solicitud de firma certificada (acreditada/biometrica). |
| POST | `/api/equisigner/solicitud/anular/guid` | Anula una solicitud puntual identificada por su Id, creando una nueva solicitud con estado Cancelado. |
| POST | `/api/equisigner/solicitud/anular` | Anula la ultima solicitud vigente de una Identificacion en una Entidad, creando una nueva solicitud con estado Cancelado. |
| POST | `/api/equisigner/solicitud/fallar` | Registra una firma fallida, creando una nueva solicitud con estado Fallido. |
| POST | `/api/equisigner/solicitud/firmar` | Firma una solicitud de forma síncrona (con o sin OTP). Es idempotente: si ya está firmada devuelve la solicitud firmada. |
| POST | `/api/equisigner/solicitud/generar-masivo` | Genera un lote de solicitudes completas, reportando el resultado por cada elemento. |
| POST | `/api/equisigner/solicitud/maestra` | Genera una solicitud maestra de firma electronica (identificacion autogenerada). |
| POST | `/api/equisigner/solicitud/masiva` | Genera un lote de firmantes (SolicitudDetalle), reportando el resultado por cada elemento. |
| POST | `/api/equisigner/solicitud/pre-firmar` | Encola la firma asíncrona de una solicitud individual en Azure Service Bus. |
| POST | `/api/equisigner/solicitud/pre-firmar-masivos` | Encola la firma asíncrona masiva de un SolicitudDetalle en Azure Service Bus. |
| POST | `/api/equisigner/solicitud/rechazar` | Rechaza una solicitud y devuelve la solicitud de rechazo creada. |
| POST | `/api/equisigner/solicitud/reprocesos/ejecutar` | Reenvia a Azure Service Bus todos los reprocesos pendientes con estado Reprocesar. |
| GET | `/api/equisigner/solicitud/ultimo-estado/{guid}` | Busca la última solicitud firmada o rechazada por guid dependiente. |
| GET | `/api/equisigner/solicitud/ultimo-estado` | Busca el último estado de la solicitud por identificación, entidad y sub-entidad. |
| GET | `/api/equisigner/solicitud/unico/{guid}/sin-documento` | Busca por IdDependiente la solicitud vigente sin documentos. |
| GET | `/api/equisigner/solicitud/unico` | Busca por IdDependiente la solicitud vigente con sus documentos (lista de cadenas Base64). |
| GET | `/api/equisigner/solicitud` | Busca solicitudes de firma aplicando filtros opcionales. |
| POST | `/api/equisigner/solicitud` | Genera una solicitud de firma y devuelve la solicitud creada. |
| POST | `/api/equisigner/solicitud-detalle/{guid}/reenviar` | Reenvia la notificacion por correo de una solicitud detalle guardada y no valida. |
| GET | `/api/equisigner/solicitud-detalle/{id}` | Obtiene el detalle de un firmante individual (SolicitudDetalle) con su solicitud maestra y documentos. |
| GET | `/api/equisigner/solicitud-detalle/completo` | Lista los firmantes por rango de fechas, con su solicitud maestra y cliente. |
| POST | `/api/equisigner/solicitud-detalle/enviar` | Envía la solicitud de firma al siguiente firmante pendiente (por Orden) de una solicitud masiva. 204 si ya no quedan pendientes. |
| POST | `/api/equisigner/solicitud-detalle/firmar` | Firma un detalle de solicitud masiva. Es idempotente: si ya está firmado devuelve el detalle firmado. |
| GET | `/api/equisigner/solicitud-detalle` | Lista los firmantes (SolicitudDetalle) de una solicitud. |
| GET | `/api/equisigner/tipo` | Obtiene el catalogo completo de tipos (Equisigner). |
| PATCH | `/api/equisigner/usuario-portal/{id}/estado` | Alterna el estado Activo/Inactivo de un usuario del portal. |
| POST | `/api/equisigner/usuario-portal/{id}/menu` | Asigna una opcion de menu a un usuario del portal. |
| PUT | `/api/equisigner/usuario-portal/{id}` | Modifica Nombre y Rol de un usuario del portal existente. |
| GET | `/api/equisigner/usuario-portal/{usuarioPortalId}/menu` | Obtiene los menus asignados a un usuario del portal administrativo (Equisigner). |
| DELETE | `/api/equisigner/usuario-portal/menu/{id}` | Desasigna (borrado logico) una opcion de menu de un usuario del portal. |
| POST | `/api/equisigner/usuario-portal/verificar` | Verifica un usuario del portal por email; si no existe lo crea y le asigna el menu por defecto. |
| GET | `/api/equisigner/usuario-portal` | Obtiene el catalogo completo de usuarios del portal administrativo (Equisigner). |
| GET | `/api/firma-masiva/carga/entrada` | Obtiene el resumen de la carpeta de entrada de una entidad. |
| GET | `/api/firma-masiva/carga/plantilla` | Descarga la plantilla Excel para Firma Masiva. |
| POST | `/api/firma-masiva/carga/validar` | Valida un Excel de Firma Masiva contra los PDFs de la carpeta de entrada. |
| GET | `/api/firma-masiva/entidades/{id}` | Obtiene una entidad de firma por su identificador. |
| GET | `/api/firma-masiva/entidades` | Obtiene el catálogo de tipos de documento disponibles para firma. |
| GET | `/api/firma-masiva/envios/{id}` | Obtiene un lote de Firma Masiva con sus filas. |
| GET | `/api/firma-masiva/envios` | Lista los lotes de Firma Masiva con filtros y paginación. |
| POST | `/api/firma-masiva/envios` | Confirma el envío de una carga validada y crea un lote de Firma Masiva. |
| POST | `/api/varios/html-to-pdf` | Convierte contenido HTML a PDF y retorna el binario en Base64. |

## Casos de uso por módulo

- **Firmas**: Aplicacion, CatalogoCredenciales (CRUD), Certificado (CRUD + por acrónimo), Cliente (upsert, consulta, sincronización con el microservicio), Entidad, Estado, Tipo,
  Solicitud (crear individual / acreditada / maestra / masiva / generar-masivo; buscar; obtener por id; único; último estado; anular; rechazar; fallar; firmar; reenviar; pre-firmar y pre-firmar masivos;
  ejecutar reprocesos), SolicitudDetalle (obtener, buscar, reenviar, firmar, enviar), Documento (listar, descargar), FirmaPublica (consulta, documento, firmar y rechazar desde el enlace), Eclisoft (7 operaciones de proxy),
  Notificaciones (correo SMTP), Redireccion (HTTP, CRM y eventos: NotificarGarantes, EjecutarFiniquito), Reintento/Reproceso (registro y ejecución), WebhookConfirmacionFirma (envío HMAC con reintentos),
  UsuarioPortal (usuarios, menús, verificación con auto-provisión).
- **FirmaMasiva**: EntidadFirma (listar/obtener), CargaEnvio (plantilla Excel, resumen de carpeta de entrada, validación Excel + PDFs), Envios (confirmar con idempotencia, listar paginado, obtener lote),
  Configuración por entidad, procesamiento Hangfire (`ProcesarLoteFirmaMasivaTrabajo`) y observador de salida.
- **Varios**: HtmlToPdf (`POST /api/varios/html-to-pdf`), que reutiliza el cliente Gotenberg de Firmas.
- **Gestión**: usuarios con permiso de visualización, grupos y asignaciones, consulta de solicitudes restringida por grupos, y la fachada `/Gestion/*`.

## Otros elementos de la API

| Elemento | Función |
|---|---|
| `GET /health` | Sonda de vida para orquestadores. |
| `IUsuarioActual` | Centraliza la lectura de claims. |
| Opciones tipadas con validación (`Cors`, `Swagger`, `Gotenberg`, `Limites`, `Hangfire`, `AlmacenDocumentos`, `FIRMA_MASIVA`, `WEBHOOK_CONFIRMACION_FIRMA`) | Fail-fast de configuración. |
| `PaginacionExtensiones.ApplyPaging` | Paginación en base de datos. |
| `CatalogosExtensiones` | Resuelve el `Guid` de un estado o tipo a partir de su código estable. |

## Fuera de alcance

| Elemento | Motivo |
|---|---|
| Autenticación y autorización (JWT, `RequireAuthorization`) | Decisión del proyecto: sin autenticación por ahora (D-03). |
| Worker/consumidor de Azure Service Bus de `pre-firmar` | Componente externo a esta API. |
| Bitácora de integraciones | Propuesta en `docs/modulos/Firmas-LevantamientoBitacoraIntegraciones.md`, no implementada. |
