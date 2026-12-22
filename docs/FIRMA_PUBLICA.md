# Endpoints públicos de firma (`/api/equisigner/firma-publica/{id}`)

Son independientes; no cambian `/api/equisigner/solicitud/*` ni `/Gestion/*`. Razón: los endpoints de consulta (`solicitud/unico/{guid}/sin-documento`) exponen identificación, correo, celular, `SignUuid`, tramas del gestor documental y la firma exige que el cliente reenvíe esos datos para firmar. Aquí el navegador solo recibe datos enmascarados y envía únicamente su decisión; el resto se toma de la solicitud almacenada y se delega en `FirmarSolicitudManejador` / `RechazarSolicitudManejador` sin modificarlos.

`{id}` es el `Id` de la solicitud original (el del enlace). Estado deducido: existe una fila hija (`IdDependiente = id`) Firmado, Rechazado o Cancelado → `Firmada`/`Rechazada`/`Anulada`; si no, la original: `Guardado/Enviado` y `SolicitudValida = 0` → `Vencida` si pasó `FechaVigencia` (hora de Ecuador) o `Pendiente`; otro caso → `NoDisponible`. Maestras o GUID desconocidos → 404.

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/{id}` | `{ id, estado, entidad, nombreFirmante, identificacionEnmascarada, emailEnmascarado, fechaVigencia, fechaResultado, motivoRechazo, requiereOtp, puedeFirmar, documentos[{id,nombre,extension}] }` (`Cache-Control: no-store`) |
| GET | `/{id}/documentos/{docId}[?descargar=true]` | PDF en línea o adjunto; 404 si el documento no es de esa solicitud (original si está pendiente, firmado si está firmada) |
| POST | `/{id}/firmar` `{aceptaTerminos, otp?}` | `{ estado:"Firmada", fechaResultado, mensaje }`; 400 sin aceptación, OTP inválido (si la entidad lo exige) o estado no firmable; 404; 503 firma en curso. Reintentar sobre una ya firmada devuelve el resultado previo |
| POST | `/{id}/rechazar` `{motivo}` | `{ estado:"Rechazada", ... }`; motivo obligatorio ≤ 300; solo si está pendiente |

OTP: `requiereOtp = Entidad.Otp == 1`; entonces se usa la credencial `ECLISOFTAUTENTICACIONOTP` y el código recibido se guarda en `Solicitud.Usuario`. **El backend no verifica ese código**: el OTP que se envía a Eclisoft sale de la credencial y `generar-otp` se invoca dentro de la propia firma. No existe, por tanto, un endpoint de reenvío de OTP previo a firmar.

Seguridad: sin autenticación, el GUID del enlace (no adivinable) y la vigencia son la única protección. Recomendado a futuro: limitar intentos por IP, token de un solo uso o verificación del OTP real antes de firmar, caducidad corta del enlace.
