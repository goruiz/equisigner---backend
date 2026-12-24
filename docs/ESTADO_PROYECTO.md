# Estado del proyecto Equisigner (archivo vivo)

> Fuente de verdad de en qué punto estamos. Se actualiza en cada avance, decisión, hallazgo o cambio.
> Nunca escribir aquí secretos, contraseñas, tokens ni cadenas de conexión reales.

## 1. Qué es Equisigner
Sistema de firma electrónica de documentos de una aseguradora. Recibe un PDF y los datos del cliente, crea una solicitud de firma, envía al cliente un correo con un enlace y el cliente firma. La firma real la hace un proveedor externo (Eclisoft) vía HTTP REST. Al terminar se avisa al CRM, al gestor documental y a un webhook.

Estados principales (`CodigosCatalogo.Estados`): `GUARDADO`, `ENVIADO`, `FIRMADO`, `RECHAZADO`, `FALLIDO`, `CANCELADO`, `REPROCESAR` y variantes.

Partes de usuario:
- **Portal interno:** consulta de solicitudes; administración de usuarios y grupos.
- **Página pública de firma:** la que abre el cliente desde el enlace del correo.

## 2. Alcance
Aplicación independiente: frontend, backend y base de datos SQL Server propios. Prioridad: 1) corrección funcional, 2) calidad arquitectónica, 3) optimización.

## 3. Arquitectura actual
- **Frontend:** repositorio `equisigner---frontend`. Angular, PrimeNG, standalone, OnPush, signals, Vitest.
- **Backend:** este repositorio. .NET 10, Minimal APIs, vertical slice, EF Core / SQL Server, xUnit. Solución `Equisigner.slnx` con `src/Equisigner.Api`, `tests/Equisigner.Tests` y `tools/EclisoftSimulado`.
- Backend: módulos Firmas (Eclisoft, webhook, reprocesos, UsuarioPortal), FirmaMasiva (Hangfire), Varios (HTML a PDF) y Gestión (Grupo, GrupoEntidad, GrupoUsuarioEntidad, PermisoVisualizacion, UsuarioEntidad) con fachada `/Gestion/*` (25 endpoints, envoltura `{datos, codigo, mensaje}`). Rutas nativas bajo `/api/equisigner/...`, sin sobre y con identificadores `Guid`.
- Catálogos `Estado`, `Tipo` y `Entidad` con `Codigo` estable (`CodigosCatalogo`); `Entidad` y `Aplicacion` con `CodigoIntegracion` para los sistemas externos.
- Frontend: tres pantallas (consulta de solicitudes, grupos, usuarios-entidad) y la pantalla Nueva solicitud; permisos en un único servicio; usuario actual desde configuración (no hay SSO).
- Página pública de firma `/firmar/:guid`, endpoints `/api/equisigner/firma-publica/{id}` (consulta, documento, firmar, rechazar).
- Soporte de prueba local: sembrado solo en Development (`SembradoFirmaLocal`) y simulador Eclisoft (`tools/EclisoftSimulado`). Guía: `docs/PRUEBA_FIRMA_LOCAL.md`.

## 4. Decisiones vigentes
- D-03: API SIN autenticación por ahora. Documentarlo siempre como riesgo.
- D-26: PDFsharp fijado en 6.2.4 (6.5.1 exigía licencia y rompía `POST /api/equisigner/solicitud`); cubierto por `ValidacionPdfPruebas`.
- D-27 a D-30: códigos estables de catálogo, contrato HTTP sin duplicados, documentos solo en el almacén, sincronización de clientes tolerante (ver `DECISIONES.md`).
- SMTP: MailKit; TLS siempre (465/2465 implícito, resto STARTTLS). Configuración en la sección `Smtp` (Resend); respaldo: credencial `ENVIOCORREOELECTRONICO`.

## 5. Estado actual
**Verificado**
- Compilación del backend y migración `Inicial` aplicada contra una SQL Server LocalDB vacía (25 tablas; solo estados, tipos y permisos sembrados).
- Flujo de firma extremo a extremo contra el simulador + SQL Server LocalDB (verificación previa a los últimos cambios de contrato).

**NO verificado**
- Firma con Eclisoft real.
- Entrega real de correos por SMTP.
- Tests contra SQL Server real (los tests usan InMemory: no validan índices filtrados ni restricciones).
- Visor de PDF en navegador de escritorio y móvil.
- Portal en navegador contra el backend real tras el cambio de contrato (identificadores `Guid`, sin sobre).

## 6. Pendientes priorizados
1. Credenciales Eclisoft (ambiente de pruebas): URLs por paso, usuario, contraseña, tokens (las da la empresa). Se cargan en `Equisigner.CatalogoCredencial` por user-secrets o variables de entorno, con el sembrado de Development.
2. Verificar la entrega real con Resend: cargar `Smtp:Contrasena`/`Smtp:Remitente` y llamar a `POST /api/equisigner/diagnostico/correo?destino=...`.
3. Prueba E2E con servicios reales: crear solicitud, recibir correo, firmar en `/firmar/{guid}`, descargar firmado desde la consulta.
4. Prueba E2E en navegador del portal y de la página de firma contra backend real (p. ej. Playwright).
5. Tests de integración contra SQL Server real (Testcontainers o LocalDB).
6. OTP: el backend no verifica el código; Eclisoft lo genera en el flujo. Sin reenvío ni cuenta atrás. Decidir con Eclisoft real.
7. Autenticación y autorización: decidir SSO empresa u OIDC/JWT genérico; proteger administración, permisos en servidor, límite de intentos y vigencia del enlace público.
8. Cifrar secretos de `CatalogoCredencial` y `Certificado` (hoy texto plano).
9. BD de producción: alojamiento y aplicación de migraciones.
10. Confirmar con producto las suposiciones S-01 a S-12 de `docs/GESTION.md`.
11. Validar servicios externos: Azure Service Bus (pre-firma y reprocesos), gestor documental, CRM, microservicio de clientes, Gotenberg, contrato del webhook (provisional).
12. CI/CD, Docker y observabilidad (nada existe aún).
13. Menores: firma masiva por detalle no cubierta en página pública; eliminar usuario/grupo sin confirmación.

## 7. Cómo ejecutar y probar
```powershell
# Backend (primera vez: dotnet dev-certs https --trust)
dotnet run --project src/Equisigner.Api --launch-profile https   # https://localhost:7164, Swagger en /swagger

# Frontend (primera vez: npm install)
npm start                                                        # http://localhost:4200

# Tests
dotnet test Equisigner.slnx
npm test -- --watch=false
```
En Development el backend usa LocalDB, aplica migraciones y siembra el admin `admin@equisigner.example` con 12 solicitudes de ejemplo. Si la API está corriendo, `dotnet test` puede fallar por bloqueo de archivos: detenerla antes. Ver también `docs/EJECUTAR.md`.

## 8. Reglas de trabajo
1. No inventar funcionalidades; si algo cambia el comportamiento, documentarlo.
2. Sin TODO, métodos vacíos ni código incompleto.
3. Sin secretos en repo ni chat (user-secrets o variables de entorno).
4. No `git add` ni `git commit` sin que se pida.
5. Verificar antes de afirmar; informar honestamente lo no verificado.
6. Actualizar este archivo en cada avance.
7. Responder en español, directo, sin información innecesaria.
