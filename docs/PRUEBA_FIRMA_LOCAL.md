# Probar la firma y el correo en local

Guía para recorrer el flujo completo (crear solicitud, abrir el enlace, firmar o rechazar, descargar el firmado) en un equipo de desarrollo.

## Piezas

| Pieza | Qué es | Ubicación |
|---|---|---|
| API | Backend (Development, LocalDB) | `src/Equisigner.Api` |
| Página de firma | Frontend Angular, ruta pública `/firmar/:guid` | repo `equisigner---frontend` |
| Eclisoft simulado | Mínima API que imita las 7 llamadas de Eclisoft | `tools/EclisoftSimulado` |
| SMTP | **Servidor real con TLS** (Resend: `smtp.resend.com`; no hay simulador de correo) | externo |

## 1. Qué siembra el arranque en Development
Con `Desarrollo:FirmaLocal:Habilitado=true` (activo en `appsettings.Development.json`; ponerlo en `false` para desactivarlo) la API inserta, de forma idempotente y solo en Development, en `Equisigner.CatalogoCredencial`:

- Credenciales `ECLISOFT*` (autenticación, autenticación OTP, crear solicitud, subir documento, subir imagen, generar OTP, firmar, consultar firmado) apuntando por defecto al simulador (`http://localhost:5290`).
- `EQUISIGNERFIRMASIMPLE` con la URL de la página de firma (`http://localhost:4200/firmar/`).
- `ENVIOCORREOELECTRONICO` **solo si** configura `Desarrollo:FirmaLocal:Smtp:Host` (opcional y heredado: el correo se configura normalmente en la sección `Smtp`, ver paso 2). Sin correo configurado no hay envíos, pero el resto del flujo funciona (los envíos son best-effort).
- Las 5 plantillas `PLANTILLACORREOELECTRONICO{SOLICITUD,FIRMADO,RECHAZADO,NOTIFICANTES,NOTIFICANTESEXITO}` con HTML genérico. Marcadores que reemplaza el código: `[NOMBRECLIENTE]`, `[ENTIDAD]`, `[DETALLE]` (texto de la entidad), `[LINK]` (enlace; vacío en firmado/rechazado), `[EMAIL]`, `[EMAILSOLICITANTE]` (destinatario), `[USUARIO]` (código de la solicitud).
- La aplicación "Pruebas de firma local" y dos entidades: **"Contrato de prueba"** (`Codigo` `PRUEBA_SIN_OTP`, sin OTP) y **"Contrato de prueba con OTP"** (`PRUEBA_CON_OTP`). Sus `Guid` salen de `GET /api/equisigner/entidad` (campo `codigo`). Además se asegura el catálogo base de estados y tipos. Para pruebas de certificado no hace falta ninguna fila: el flujo no consulta la tabla `Certificado`.

No sobrescribe filas existentes salvo que active `Desarrollo:FirmaLocal:Sobrescribir=true` (útil al cambiar de simulador a Eclisoft real).

## 2. Secretos (nunca en el repositorio)
Use user-secrets (proyecto `Equisigner.Api`) o variables de entorno `Seccion__Clave`:

### Correo con Resend (sección `Smtp`)
`appsettings.json` ya trae `Host=smtp.resend.com`, `Puerto=465`, `Usuario=resend`. Solo faltan la API key y el remitente:

```powershell
cd src/Equisigner.Api
dotnet user-secrets set "Smtp:Contrasena" "<API key de Resend (re_...)>"
dotnet user-secrets set "Smtp:Remitente" "firmas@<su-dominio-verificado>"   # con Resend debe ser de un dominio verificado (o onboarding@resend.dev solo para pruebas)
dotnet user-secrets set "Smtp:NombreRemitente" "Equisigner"                  # opcional
```

En otros entornos use variables de entorno: `Smtp__Contrasena`, `Smtp__Remitente`. TLS siempre: 465 y 2465 usan TLS implícito; 587, 2587 y 25 usan STARTTLS (no se envía nunca en claro). Si `Smtp:Host` y `Smtp:Contrasena` no están completos, se usa como respaldo la credencial `ENVIOCORREOELECTRONICO` del catálogo (`Url`=host, `Token`=puerto, `Usuario`/`Contrasena`, `Otp`=remitente).

**Probar el envío** (solo Development, tras arrancar la API): `POST /api/equisigner/diagnostico/correo?destino=<su-correo>`. Responde `{ enviado: true }` o 502 con el error exacto (autenticación, remitente no verificado, etc.). Resend limita el ritmo de envío (por defecto ~2 peticiones/s); en lotes masivos grandes puede rechazar correos y el fallo queda en el log.

Alternativa heredada (opcional): sembrar la credencial SMTP del catálogo en Development:

```powershell
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Host" "smtp.gmail.com"        # opcional: siembra la credencial ENVIOCORREOELECTRONICO (respaldo)
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Puerto" "587"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Usuario" "<su-cuenta>@gmail.com"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Contrasena" "<contraseña>"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Remitente" "<su-cuenta>@gmail.com"   # opcional; por defecto el usuario
```

Eclisoft **real**: defina `Desarrollo:FirmaLocal:Eclisoft:Usuario`, `:Contrasena`, `:Otp` y, para cada operación, la URL completa en `Desarrollo:FirmaLocal:Eclisoft:Urls:{Autenticacion|CrearSolicitud|SubirDocumento|SubirImagen|GenerarOtp|FirmarDocumento|ConsultarDocumentoFirmado}` (las que reciben signuuid terminan en `/`), más `Sobrescribir=true` la primera vez.

## 3. Arranque
```powershell
# Terminal 1: API (https://localhost:7164). En Development arranca sola el simulador de Eclisoft (http://localhost:5290) y lo cierra al apagarse.
dotnet run --project src/Equisigner.Api --launch-profile https
# Terminal 2: frontend (http://localhost:4200)
cd "../equisigner---frontend"; npm start
```
CORS ya permite `http://localhost:4200`.

Simulador automático: lo lanza la API (`SimuladorEclisoftLocal`) **solo si el catálogo `CatalogoCredencial` apunta a `localhost`** (con credenciales de un Eclisoft real no se inicia) y salvo que `Desarrollo:FirmaLocal:IniciarSimulador` sea `false`, que se usen URL reales en `Eclisoft:Urls` o que `BaseUrl` no sea local. Si ya hay algo escuchando en ese puerto (p. ej. un simulador abierto a mano) lo reutiliza. Tarda unos segundos en estar listo tras arrancar la API. Para iniciarlo manualmente: `dotnet run --project tools/EclisoftSimulado` (variables `ECLISOFT_SIMULADO_URL` / `_USUARIO` / `_CONTRASENA` / `_OTP`). El enlace de las solicitudes nuevas sale de `Firma:UrlBasePaginaFirma` (`http://localhost:4200/firmar/` en Development).

## 4. Crear una solicitud
`POST /api/equisigner/solicitud` (Swagger) con, por ejemplo: `entidadId: "<Guid de la entidad PRUEBA_SIN_OTP>"`, `identificacion`, `email`, `celular`, `codigo`, `envioLink: 1` (envía el correo con el enlace), `emailNotificantes` opcional, `archivo: ["<PDF en Base64>"]` y, opcionalmente, `cliente: { identificacion, nombres, apellidoPaterno, ... }` (`identificacion` es obligatoria dentro de `cliente`). Responde 201 con la solicitud creada (sin sobre): `urlFirma` = `http://localhost:4200/firmar/{id}`. Los errores salen como 400/404 con `{ mensaje }`. Si la credencial `MICROSERVICIOSCONSULTARCLIENTE` no está sembrada, la creación continúa con los datos recibidos y registra un aviso.

## 5. Firmar
Abra `urlFirma` (o el enlace recibido por correo): revise el PDF, confirme y firme (con la entidad `PRUEBA_CON_OTP` se pide un código de 4 a 8 dígitos; el simulador acepta cualquiera, y el flujo firma con el OTP de la credencial). También se puede por HTTP:

```
GET  /api/equisigner/firma-publica/{id}                      -> estado, datos enmascarados, documentos
GET  /api/equisigner/firma-publica/{id}/documentos/{docId}   -> PDF
POST /api/equisigner/firma-publica/{id}/firmar     { "aceptaTerminos": true, "otp": "123456" }
POST /api/equisigner/firma-publica/{id}/rechazar   { "motivo": "..." }
```

## 6. Ver el resultado
- Interna: `GET /api/equisigner/solicitud/unico?guid={id}` devuelve el estado `Firmado` y los documentos (Base64) firmados; `GET /api/equisigner/solicitud` lista las solicitudes. El portal de administración también las muestra.
- El PDF firmado por el simulador es el original con una marca `FIRMADO CON ECLISOFT SIMULADO` al final (no hay firma criptográfica).
- Correos: tras firmar se intenta enviar "FIRMADO" (con adjunto) y, si hay `emailNotificantes`, la notificación de éxito; tras rechazar, "RECHAZADO". Un fallo SMTP se registra en el log y **no** impide firmar/rechazar. `POST /api/equisigner/solicitud/{id}/reenviar` reenvía el enlace y sí devuelve 500 si SMTP falla.

## 7. Diagnóstico y errores frecuentes
**Antes de firmar**, solo en Development: `GET /api/equisigner/diagnostico/eclisoft` revisa las 8 credenciales `ECLISOFT*` del catálogo (existen, URL válida, URL con `/` final si lleva signuuid, usuario/contraseña/OTP) y dice a dónde apuntan: `SIMULADOR LOCAL`, `ECLISOFT REAL` o `MEZCLA` (esta última falla siempre). Con `?probar=true` además comprueba que cada URL responda y se **autentica de verdad** (solo el paso 1: no crea solicitudes ni envía OTP). Nunca devuelve contraseñas. Al arrancar, la API deja el mismo resumen en el log ("Diagnóstico Eclisoft: ...").

La firma revisa **todas** las credenciales antes de llamar a Eclisoft, así que un error de configuración sale de inmediato y no deja nada creado en Eclisoft. Cada fallo queda en el log (`La firma de la solicitud {Guid} falló (...)`) y, en Development, también en la traza de consola.

| Respuesta | Causa | Qué hacer |
|---|---|---|
| 400 `La configuración de ECLISOFT está incompleta o es incorrecta: [X] ...` | Falta una credencial, está inactiva/eliminada, la URL es inválida o no termina en `/`, o falta usuario/contraseña | Corregir esa fila de `Equisigner.CatalogoCredencial` (el mensaje dice cuál y por qué) |
| 400 `No hay OTP para firmar` | La columna `Otp` de la credencial está vacía y el cliente no digitó código | Cargar `Otp` en la credencial o digitar el código recibido |
| 400 `Fallo la autenticacion en ECLISOFT: HTTP 401 ...` | Usuario/contraseña de la credencial incorrectos | Revisar `Usuario`/`Contrasena` |
| 400 `... HTTP 400 ...` al crear la solicitud | Eclisoft rechazó los datos del firmante (cédula, correo, celular, nombres) | Revisar la traza paso 2; los nombres "..." se avisan con `ATENCION` (cargar `MICROSERVICIOSCONSULTARCLIENTE` o enviar `cliente`) |
| 400 `... rechazó la firma ... HTTP 4xx` | OTP o posición de firma inválidos | Revisar la traza paso 6 |
| 503 `El servicio de firma electrónica no está disponible` | Sin conexión, URL inválida o tiempo agotado con Eclisoft | En Development la respuesta trae `detalle` (paso y URL); en el resto de ambientes está en el log |
| 500 tras el paso 6 (`ECLISOFT firmó el documento pero no lo devolvió`) | Eclisoft firmó pero falló la descarga del PDF (paso 7) | Conciliar manualmente con el `signuuid` que indica el mensaje |

Si el diagnóstico con `probar=true` da **403 HTML** en todas las URL, el servidor está rechazando peticiones sin `User-Agent`; el diagnóstico y el cliente de firma ya envían `User-Agent: Equisigner`. Un 403 que persista es un bloqueo de red (lista de IP permitidas / VPN).

## Limitaciones y hallazgos
- **El simulador NO sustituye pruebas con Eclisoft real**: no valida certificados ni formatos de posición, el OTP es fijo y la "firma" es una marca.
- **PDFsharp**: se fijó en 6.2.4 (D-26) porque 6.5.1 exigía licencia y rompía `POST /api/equisigner/solicitud`. La creación de solicitudes con PDF queda cubierta por `ValidacionPdfPruebas`; la verificación E2E original insertó la solicitud directo en la base antes de este arreglo.
- Sin SMTP real no se verificó la **entrega** de correos, solo el intento y la tolerancia al fallo.
- Sin autenticación (decisión D-03): el firmante se identifica solo por el GUID del enlace.
