# Funcionalidades migradas y omitidas

Origen: repositorio de otro producto del que se extrajeron los módulos Firmas, FirmaMasiva y utilitario HtmlToPdf. Total de rutas migradas: **73** (72 del origen + `GET /api/equisigner/aplicacion`, ver nota) y `GET /health` (nuevo).
Todas conservan ruta, verbo, DTO y comportamiento; solo se eliminó `.RequireAuthorization()` (sin autenticación por ahora, `DECISIONES.md` D-03).

## Endpoints migrados

Generados desde Swagger de la API en ejecución (`/swagger/v1/swagger.json`).

| Verbo | Ruta | Resumen |
|---|---|---|
| GET | `/api/equisigner/aplicacion` | Obtiene el catálogo de aplicaciones activas de Equisigner. |
| POST | `/api/equisigner/catalogo-credencial` | Crea una nueva credencial de integración externa. |
| GET | `/api/equisigner/catalogo-credencial` | Lista todas las credenciales de integración externa no eliminadas. |
| PUT | `/api/equisigner/catalogo-credencial/{id}` | Edita una credencial de integración externa existente. |
| DELETE | `/api/equisigner/catalogo-credencial/{id}` | Elimina (borrado lógico) una credencial de integración externa. |
| GET | `/api/equisigner/catalogo-credencial/{id}` | Obtiene una credencial de integración externa por su Id. |
| POST | `/api/equisigner/certificado` | Crea un nuevo certificado digital. |
| GET | `/api/equisigner/certificado` | Lista todos los certificados digitales no eliminados. |
| GET | `/api/equisigner/certificado/listar-by-acronimo` | Obtiene el certificado digital activo por acronimo (compatible con el legacy ListarByAcronimo). |
| PUT | `/api/equisigner/certificado/{id}` | Edita un certificado digital existente. |
| DELETE | `/api/equisigner/certificado/{id}` | Elimina (borrado lógico) un certificado digital. |
| GET | `/api/equisigner/certificado/{id}` | Obtiene un certificado digital por su Id. |
| PUT | `/api/equisigner/cliente` | Crea o actualiza un cliente por Identificacion (upsert unificado, equivalente a Guardar/Modificar del legacy). |
| GET | `/api/equisigner/cliente` | Obtiene el catalogo completo de clientes (Equisigner). |
| POST | `/api/equisigner/cliente/sincronizar-microservicio` | Consulta el microservicio externo de clientes y sincroniza el resultado localmente. |
| GET | `/api/equisigner/cliente/{identificacion}` | Obtiene un cliente del catalogo Equisigner por su identificacion. |
| GET | `/api/equisigner/documento` | Lista los metadatos de los documentos asociados a una Solicitud. |
| POST | `/api/equisigner/documento/migrar-almacen` | Migra por lotes los documentos guardados en Base64 hacia la carpeta compartida. |
| GET | `/api/equisigner/documento/{id}/descargar` | Descarga el binario de un Documento. |
| POST | `/api/equisigner/eclisoft/autenticar` | Autentica contra ECLISOFT y retorna el id_token. |
| POST | `/api/equisigner/eclisoft/consultar-documento-firmado` | Consulta los documentos firmados en ECLISOFT para la lista de ids indicada. |
| POST | `/api/equisigner/eclisoft/crear-solicitud` | Crea la solicitud de firma en ECLISOFT. |
| POST | `/api/equisigner/eclisoft/firmar` | Ejecuta la firma del documento en ECLISOFT con el OTP y las posiciones de firma indicadas. |
| POST | `/api/equisigner/eclisoft/generar-otp` | Solicita a ECLISOFT la generacion del OTP para la solicitud identificada por signuuid. |
| POST | `/api/equisigner/eclisoft/subir-documento` | Sube un documento a la solicitud ECLISOFT identificada por signuuid. |
| POST | `/api/equisigner/eclisoft/subir-imagen` | Genera el QR local y lo sube a la solicitud ECLISOFT identificada por signuuid. |
| GET | `/api/equisigner/entidad` | Obtiene el catalogo completo de configuraciones de entidad de firma (Equisigner). |
| GET | `/api/equisigner/estado` | Obtiene el catálogo completo de estados (Equisigner). |
| GET | `/api/equisigner/etl-migracion-datos/diagnostico` | Compara conteos de origen y destino. nombreTabla selecciona una tabla destino sin esquema; al omitirlo consulta todo el catalogo. |
| POST | `/api/equisigner/etl-migracion-datos/migrar` | Migra desde legacy la tabla destino indicada en nombreTabla, sin esquema. Si se omite, conserva la migracion completa con tablasExcluidas opcionales. Requiere token de seguridad. |
| GET | `/api/equisigner/menu` | Obtiene el catalogo completo de opciones de menu del portal administrativo (Equisigner). |
| GET | `/api/equisigner/solicitud` | Busca solicitudes de firma aplicando filtros opcionales. |
| POST | `/api/equisigner/solicitud` | Genera una solicitud y devuelve el sobre compatible con el legacy. |
| GET | `/api/equisigner/solicitud-detalle` | Lista los firmantes (SolicitudDetalle) por solicitud o por rango de fechas. |
| GET | `/api/equisigner/solicitud-detalle/enviar` | Envia la solicitud de firma al siguiente firmante pendiente (por Orden) de una solicitud masiva. |
| POST | `/api/equisigner/solicitud-detalle/firmar` | Firma un detalle de solicitud masiva, replicando el contrato legacy Gestion/Solicitud/Detalle/Firmar. |
| POST | `/api/equisigner/solicitud-detalle/{guid}/reenviar` | Reenvia la notificacion por correo de una solicitud detalle guardada y no valida. |
| GET | `/api/equisigner/solicitud-detalle/{id}` | Obtiene el detalle de un firmante individual (SolicitudDetalle) con su solicitud maestra y documentos. |
| POST | `/api/equisigner/solicitud/acreditada` | Genera una solicitud de firma certificada (acreditada/biometrica). |
| POST | `/api/equisigner/solicitud/anular` | Anula la ultima solicitud vigente de una Identificacion en una Entidad, creando una nueva solicitud con estado Cancelado. |
| POST | `/api/equisigner/solicitud/anular/guid` | Anula una solicitud puntual identificada por su Id, creando una nueva solicitud con estado Cancelado. |
| POST | `/api/equisigner/solicitud/fallar` | Registra una firma fallida, creando una nueva solicitud con estado Fallido. |
| POST | `/api/equisigner/solicitud/firmar` | Firma una solicitud de forma sincrona (con o sin OTP), replicando el contrato publico legacy Gestion/Solicitud/Firmar. |
| POST | `/api/equisigner/solicitud/generar-masivo` | Genera un lote de solicitudes completas, reportando el resultado por cada elemento. |
| POST | `/api/equisigner/solicitud/maestra` | Genera una solicitud maestra de firma electronica (identificacion autogenerada). |
| POST | `/api/equisigner/solicitud/masiva` | Genera un lote de firmantes (SolicitudDetalle), reportando el resultado por cada elemento. |
| POST | `/api/equisigner/solicitud/pre-firmar` | Encola la firma asincrona de una solicitud individual en Azure Service Bus. |
| POST | `/api/equisigner/solicitud/pre-firmar-masivos` | Encola la firma asincrona masiva de un SolicitudDetalle en Azure Service Bus. |
| POST | `/api/equisigner/solicitud/rechazar` | Rechaza una solicitud y devuelve el sobre compatible con el legacy. |
| POST | `/api/equisigner/solicitud/reprocesos/ejecutar` | Reenvia a Azure Service Bus todos los reprocesos pendientes con estado Reprocesar. |
| GET | `/api/equisigner/solicitud/ultimo-estado` | Busca el ultimo estado de la solicitud por identificacion, entidad y subentidad (compatible con el legacy). |
| GET | `/api/equisigner/solicitud/ultimo-estado/{guid}` | Busca la ultima solicitud firmada o rechazada por guid dependiente (compatible con el legacy). |
| GET | `/api/equisigner/solicitud/unico` | Busca por IdDependiente la solicitud vigente con sus documentos (lista de cadenas Base64), con el contrato legacy. |
| GET | `/api/equisigner/solicitud/unico/{guid}/sin-documento` | Busca por IdDependiente la solicitud vigente sin documentos, con el contrato legacy. |
| POST | `/api/equisigner/solicitud/{guid}/reenviar` | Reenvia al correo registrado el enlace de una solicitud individual pendiente y vigente. |
| GET | `/api/equisigner/solicitud/{id}` | Obtiene el detalle completo de una solicitud de firma por su Id. |
| GET | `/api/equisigner/tipo` | Obtiene el catalogo completo de tipos (Equisigner). |
| GET | `/api/equisigner/usuario-portal` | Obtiene el catalogo completo de usuarios del portal administrativo (Equisigner). |
| DELETE | `/api/equisigner/usuario-portal/menu/{id}` | Desasigna (borrado logico) una opcion de menu de un usuario del portal. |
| POST | `/api/equisigner/usuario-portal/verificar` | Verifica un usuario del portal por email; si no existe lo crea y le asigna el menu por defecto. |
| PUT | `/api/equisigner/usuario-portal/{id}` | Modifica Nombre y Rol de un usuario del portal existente. |
| PATCH | `/api/equisigner/usuario-portal/{id}/estado` | Alterna el estado Activo/Inactivo de un usuario del portal. |
| POST | `/api/equisigner/usuario-portal/{id}/menu` | Asigna una opcion de menu a un usuario del portal. |
| GET | `/api/equisigner/usuario-portal/{usuarioPortalId}/menu` | Obtiene los menus asignados a un usuario del portal administrativo (Equisigner). |
| GET | `/api/firma-masiva/carga/entrada` | Obtiene el resumen de la carpeta de entrada de una entidad. |
| GET | `/api/firma-masiva/carga/plantilla` | Descarga la plantilla Excel para Firma Masiva. |
| POST | `/api/firma-masiva/carga/validar` | Valida un Excel de Firma Masiva contra los PDFs de la carpeta de entrada. |
| GET | `/api/firma-masiva/entidades` | Obtiene el catálogo de tipos de documento disponibles para firma. |
| GET | `/api/firma-masiva/entidades/{id}` | Obtiene una entidad de firma por su identificador. |
| POST | `/api/firma-masiva/envios` | Confirma el envío de una carga validada y crea un lote de Firma Masiva. |
| GET | `/api/firma-masiva/envios` | Lista los lotes de Firma Masiva con filtros y paginación. |
| GET | `/api/firma-masiva/envios/{id}` | Obtiene un lote de Firma Masiva con sus filas. |
| POST | `/api/varios/html-to-pdf` | Convierte contenido HTML a PDF y retorna el binario en Base64. |

Nota sobre `GET /api/equisigner/aplicacion`: el origen incluía el manejador, el DTO y la documentación del endpoint, pero su archivo `PuntoEntrada` estaba **vacío (0 bytes)** y
la ruta no estaba mapeada. Se implementó el punto de entrada tal y como describía la documentación del módulo (catálogo de aplicaciones activas, solo lectura).

## Casos de uso migrados por módulo

- **Firmas**: Aplicacion, CatalogoCredenciales (CRUD), Certificado (CRUD + por acrónimo), Cliente (upsert, consulta, sincronización con microservicio), Entidad, Estado, Tipo,
  Solicitud (crear individual / acreditada / maestra / masiva / generar-masivo; buscar; obtener por id; único; último estado; anular; rechazar; fallar; firmar; reenviar; pre-firmar y pre-firmar masivos;
  ejecutar reprocesos), SolicitudDetalle (obtener, buscar, reenviar, firmar, enviar), Documento (listar, descargar, migrar al almacén), Eclisoft (7 operaciones de proxy),
  Notificaciones (correo SMTP), Redireccion (HTTP, CRM y eventos: NotificarGarantes, EjecutarFiniquito), Reintento/Reproceso (registro y ejecución), WebhookConfirmacionFirma (envío HMAC con reintentos),
  UsuarioPortal (usuarios, menús, verificación con auto-provisión), EtlMigracionDatos (diagnóstico y migración desde la BD legacy).
- **FirmaMasiva**: EntidadFirma (listar/obtener), CargaEnvio (plantilla Excel, resumen de carpeta de entrada, validación Excel + PDFs), Envios (confirmar con idempotencia, listar paginado, obtener lote),
  Configuracion por entidad, procesamiento Hangfire (`ProcesarLoteFirmaMasivaTrabajo`) y observador de salida.
- **Varios**: HtmlToPdf (`POST /api/varios/html-to-pdf`). Se conserva porque es el equivalente del `VariosController.HtmlToPDF` del sistema Equisigner y reutiliza el cliente Gotenberg de Firmas.

## Elementos nuevos (no existían en el origen)

| Elemento | Motivo |
|---|---|
| `GET /health` | Sonda de vida para orquestadores. |
| `IUsuarioActual` | Centraliza la lectura de claims (14 manejadores tenían copias). |
| Opciones tipadas con validación (`Cors`, `Swagger`, `Gotenberg`, `Limites`, `Hangfire`, `AlmacenDocumentos`, `FIRMA_MASIVA`, `WEBHOOK_CONFIRMACION_FIRMA`) | Fail-fast de configuración. |
| `PaginacionExtensiones.ApplyPaging` | Reemplaza la extensión del origen (vivía en un archivo de utilidades no portable). |

## Módulo Gestión y fachada `/Gestion/*` (Fase B, nuevo en este repositorio)

Los endpoints de `Entidad` por grupo y el módulo Gestión (Grupo, UsuarioEntidad, PermisoVisualizacion) no existían como código portable: se
**implementaron** a partir del contrato del frontend. Detalle completo (esquema de tablas, mapeo endpoint ↔ caso de uso, suposiciones) en [`GESTION.md`](GESTION.md).

| Método | Ruta (sin `/api`) | Resumen |
|---|---|---|
| POST | `/Gestion/Solicitud/GetByFilters` | Consulta paginada de solicitudes con filtros y restricción por grupos del usuario no administrador. |
| GET | `/Gestion/Solicitud/Buscar/Unico/Guid` | Detalle básico de una solicitud. |
| GET | `/Gestion/Estado/Buscar`, `/Gestion/Entidad/Buscar` | Catálogos (`id` = `IdLegacy`, propiedad `descipcion`). |
| GET | `/Gestion/Documento/Descargar` | PDFs en base64 de una solicitud (arreglo sin envoltura). |
| GET | `/Gestion/UsuarioEntidad/ObtenerPermisosByEmail` | Permiso del usuario actual. |
| POST/GET/PUT/DELETE | `/Gestion/UsuarioEntidad/{GetByFilters,GetById,Crear,Actualizar,Eliminar,PermisosVisualizacion,BuscarPorGrupo,BuscarNoAsignadosPorGrupo}` | Usuarios con permiso de visualización. |
| POST/GET/PUT/DELETE | `/Gestion/Grupo/{GetByFilters,GetById,Crear,Actualizar,Eliminar,AgregarEntidad,QuitarEntidad,AgregarUsuario,QuitarUsuario}` | Grupos y asignaciones (baja lógica con reactivación). |
| GET | `/Gestion/Entidad/{BuscarPorGrupo,BuscarNoAsignadasPorGrupo}` | Entidades por grupo. |

Cambios aditivos en el núcleo de Firmas: `BuscarSolicitudesManejador.EjecutarPaginadoAsync`, filtros opcionales en `BuscarSolicitudesSolicitudDto` y `IdLegacy` en los
DTO de `GET /api/equisigner/estado` y `/entidad` (D-22).

## Omitido (con motivo)

| Elemento del origen | Motivo |
|---|---|
| Módulos de otros dominios del origen: el dominio principal de ese producto, Cumplimiento, Enriquecimiento, Listas, GestionScripts, Twilio/Comunicaciones, ClienteUnico, Precancelaciones, Coberturas, Ventas, Documentos, Usuarios, Canal, Producto, Reporteria | No pertenecen a Equisigner. |
| Contextos EF de otros dominios (cuatro `DbContext` y sus fábricas) | Bases de datos ajenas al producto. `IFabricaContextoBaseDatos` solo expone el contexto Equisigner y la conexión SQL del ETL. |
| Paquetes Twilio, AseClient (Sybase), IBM DB2, Oracle, MySql, ODBC, MiniExcel, CsvHelper, BCrypt, Dapper, ApplicationInsights, EFCore.BulkExtensions, Azure.Storage.Blobs, Azure.Identity/KeyVault | Verificado por búsqueda: el código de Firmas/FirmaMasiva no los usa. |
| Azure Key Vault (`AgregarKeyVault`, `IKeyVaultService`) | Solo alimentaba cadenas de conexión/secretos de otros módulos; la configuración se resuelve con user-secrets/variables de entorno. |
| JWT Bearer, `AddAuthorization("RequireToken")` y `.RequireAuthorization()` | Decisión del proyecto: sin autenticación por ahora (D-03). |
| Hangfire `AddHangfire` genérico para otros trabajos (Cumplimiento/Enriquecimiento) | Se conserva Hangfire solo para Firma Masiva. |
| `ValidacionContratosCaracteristicaFiltro` (filtro de DataAnnotations por namespace) | No lo aplicaba ningún endpoint de Firmas/FirmaMasiva (solo Cumplimiento). |
| `ErrorHandlerMiddleware` legacy / `AppException` (`Common`) | Sustituido por `ManejadorErroresMiddleware`; no lo usa Firmas. |
| Historial de 40 migraciones EF (ETL por fases, creación/eliminación de GestionPortalInterno) | Reemplazado por una migración inicial consolidada (D-06). El **motor ETL se conserva**. |
| Worker/consumidor de Azure Service Bus de `pre-firmar` | Ya estaba fuera de alcance en el origen; opera como componente externo. |
| Tabla `ReprocesoDetalle` | El origen decidió no migrarla (reemplazada por logging estructurado). |
| Scripts SQL, Dockerfile, pipelines, documentos de cronograma, `AGENTS.md`, skills y planes de otros módulos | No aplican / específicos del repositorio de origen. |
| Archivo `_tmp_credenciales_correo_meta.txt` y `settings/appsettings.*.json` reales | No se leyeron ni copiaron (posibles secretos); se crearon appsettings nuevos con placeholders. |
