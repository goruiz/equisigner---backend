# Probar la firma y el correo en local

Guía para recorrer el flujo completo (crear solicitud, abrir el enlace, firmar o rechazar, descargar el firmado) en un equipo de desarrollo.

## Piezas

| Pieza | Qué es | Ubicación |
|---|---|---|
| API | Backend (Development, LocalDB) | `src/Equisigner.Api` |
| Página de firma | Frontend Angular, ruta pública `/firmar/:guid` | repo `equisigner---frontend` |
| Eclisoft simulado | Mínima API que imita las 7 llamadas de Eclisoft | `tools/EclisoftSimulado` |
| SMTP | **Servidor real con TLS** (no hay simulador de correo) | externo |

## 1. Qué siembra el arranque en Development
Con `Desarrollo:FirmaLocal:Habilitado=true` (activo en `appsettings.Development.json`; ponerlo en `false` para desactivarlo) la API inserta, de forma idempotente y solo en Development, en `Equisigner.CatalogoCredencial`:

- Credenciales `ECLISOFT*` (autenticación, autenticación OTP, crear solicitud, subir documento, subir imagen, generar OTP, firmar, consultar firmado) apuntando por defecto al simulador (`http://localhost:5290`).
- `EQUISIGNERFIRMASIMPLE` con la URL de la página de firma (`http://localhost:4200/firmar/`).
- `ENVIOCORREOELECTRONICO` **solo si** configura `Smtp:Host` (ver paso 3). Sin él no hay correos, pero el resto del flujo funciona (los envíos son best-effort).
- Las 5 plantillas `PLANTILLACORREOELECTRONICO{SOLICITUD,FIRMADO,RECHAZADO,NOTIFICANTES,NOTIFICANTESEXITO}` con HTML genérico. Marcadores que reemplaza el código: `[NOMBRECLIENTE]`, `[ENTIDAD]`, `[DETALLE]` (texto de la entidad), `[LINK]` (enlace; vacío en firmado/rechazado), `[EMAIL]`, `[EMAILSOLICITANTE]` (destinatario), `[USUARIO]` (código de la solicitud).
- La aplicación "Pruebas de firma local" y dos entidades: **"Contrato de prueba"** (`Codigo` `PRUEBA_SIN_OTP`, sin OTP) y **"Contrato de prueba con OTP"** (`PRUEBA_CON_OTP`). Sus `Guid` salen de `GET /api/equisigner/entidad` (campo `codigo`). Además se asegura el catálogo base de estados y tipos. Para pruebas de certificado no hace falta ninguna fila: el flujo no consulta la tabla `Certificado`.

No sobrescribe filas existentes salvo que active `Desarrollo:FirmaLocal:Sobrescribir=true` (útil al cambiar de simulador a Eclisoft real).

## 2. Secretos (nunca en el repositorio)
Use user-secrets (proyecto `Equisigner.Api`) o variables de entorno `Seccion__Clave`:

```powershell
cd src/Equisigner.Api
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Puerto" "587"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Usuario" "<su-cuenta>@gmail.com"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Contrasena" "<contraseña de aplicación>"
dotnet user-secrets set "Desarrollo:FirmaLocal:Smtp:Remitente" "<su-cuenta>@gmail.com"   # opcional; por defecto el usuario
```

El código fuerza `EnableSsl = true`, así que el servidor debe ofrecer TLS (Gmail con **contraseña de aplicación**, Mailtrap, etc.). Un servidor SMTP local sin TLS (MailHog, smtp4dev sin TLS) **no funciona** y no se modificó el código para permitirlo. El remitente sale del campo `Otp` de la credencial (o el usuario si está vacío).

Eclisoft **real**: defina `Desarrollo:FirmaLocal:Eclisoft:Usuario`, `:Contrasena`, `:Otp` y, para cada operación, la URL completa en `Desarrollo:FirmaLocal:Eclisoft:Urls:{Autenticacion|CrearSolicitud|SubirDocumento|SubirImagen|GenerarOtp|FirmarDocumento|ConsultarDocumentoFirmado}` (las que reciben signuuid terminan en `/`), más `Sobrescribir=true` la primera vez.

## 3. Arranque
```powershell
# Terminal 1: simulador (http://localhost:5290; variables ECLISOFT_SIMULADO_URL / _USUARIO / _CONTRASENA / _OTP)
dotnet run --project tools/EclisoftSimulado
# Terminal 2: API (https://localhost:7164)
dotnet run --project src/Equisigner.Api --launch-profile https
# Terminal 3: frontend (http://localhost:4200)
cd "../equisigner---frontend"; npm start
```
CORS ya permite `http://localhost:4200`. El enlace de las solicitudes nuevas sale de `Firma:UrlBasePaginaFirma` (`http://localhost:4200/firmar/` en Development).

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

## Limitaciones y hallazgos
- **El simulador NO sustituye pruebas con Eclisoft real**: no valida certificados ni formatos de posición, el OTP es fijo y la "firma" es una marca.
- **PDFsharp**: se fijó en 6.2.4 (D-26) porque 6.5.1 exigía licencia y rompía `POST /api/equisigner/solicitud`. La creación de solicitudes con PDF queda cubierta por `ValidacionPdfPruebas`; la verificación E2E original insertó la solicitud directo en la base antes de este arreglo.
- Sin SMTP real no se verificó la **entrega** de correos, solo el intento y la tolerancia al fallo.
- Sin autenticación (decisión D-03): el firmante se identifica solo por el GUID del enlace.
