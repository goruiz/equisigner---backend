# Estado del proyecto Equisigner (archivo vivo)

> Fuente de verdad de en qué punto estamos. Se actualiza en cada avance, decisión, hallazgo o cambio.
> Nunca escribir aquí secretos, contraseñas, tokens ni cadenas de conexión reales.
> Última actualización: 2026-12-18

## 1. Qué es Equisigner
Sistema de firma electrónica de documentos de una aseguradora. Recibe un PDF y los datos del cliente, crea una solicitud de firma, envía al cliente un correo con un enlace y el cliente firma. La firma real la hace un proveedor externo (Eclisoft) vía HTTP REST. Al terminar se avisa al CRM, al gestor documental y a un webhook.

Estados principales: Guardado, Enviado, Firmado, Rechazado, Fallido, Cancelado, Reprocesar y variantes.

Partes de usuario:
- **Portal interno:** consulta de solicitudes; administración de usuarios y grupos.
- **Página pública de firma:** la que abre el cliente desde el enlace del correo.

## 2. Proyecto legacy (SOLO LECTURA, no modificar ni referenciar)
- Ruta: `C:\Users\Oswaldo\Documents\Proyectos\Portal Interno` (`Frontend` y `Backend`, cada uno con su git).
- Frontend legacy de Equisigner: `Frontend/src/app/modules/informacion-solicitudes-equisigner/` y `modules/notificaciones/eventos-notificaciones/` (diálogo de solicitud). Usaba una API externa `.../Gestion/*`.
- La API `Gestion` NO está en el árbol actual del Portal Interno. El backend de Equisigner solo existe en el historial git del Backend, rama `origin/froman_dev_migracionequisigner` (módulo "Firmas", vertical slice, .NET 10). Ya extraído y portado.
- El repositorio original de la API y del frontend de firma (`equisigner_v2`) NO está disponible: el módulo Gestión, la fachada `/Gestion/*` y la página pública de firma son reconstrucciones propias.
- El backend legacy contiene `_tmp_credenciales_correo_meta.txt` y appsettings con secretos: NO leerlos ni copiarlos.

## 3. Qué estamos haciendo
Migrar Equisigner a una aplicación totalmente independiente de Portal Interno: frontend, backend y base de datos SQL Server propios.
Prioridad: 1) fidelidad funcional, 2) calidad arquitectónica, 3) optimización.

## 4. Arquitectura actual
- **Frontend:** `C:\Users\Oswaldo\Documents\Proyectos\Equisigner - Seneca\equisigner - Frontend`. Angular 21, PrimeNG 21, standalone, OnPush, signals, Vitest.
- **Backend:** `C:\Users\Oswaldo\Documents\Proyectos\Equisigner - Seneca\equisigner - Backend`. .NET 11, Minimal APIs, vertical slice, EF Core 11 / SQL Server, xUnit. Solución `Equisigner.slnx` con `src/Equisigner.Api`, `tests/Equisigner.Tests`, `tools/EclisoftSimulado`.
- Documentación en `docs/` de cada proyecto (arquitectura, contrato API, funcionalidades migradas, decisiones, dependencias externas, Gestión, firma pública, prueba de firma local, qué es Equisigner).
- Backend: módulos Firmas, FirmaMasiva, HtmlToPdf (Eclisoft 7 llamadas, webhook, ETL, reprocesos, UsuarioPortal, firma masiva con Hangfire; rutas `/api/equisigner/...`) y Gestión (Grupo, GrupoEntidad, GrupoUsuarioEntidad, PermisoVisualizacion, UsuarioEntidad) con fachada `/Gestion/*` (25 endpoints, envoltura `{datos, codigo, mensaje}`, typos legacy como `descipcion`).
- Frontend: tres pantallas (consulta de solicitudes, grupos, usuarios-entidad); permisos en un único servicio; usuario actual desde configuración (no hay SSO); diálogo de detalle de solicitud migrado pero no abierto por ninguna pantalla.
- Página pública de firma `/firmar/:guid`, diseño propio mobile-first, endpoints `/api/equisigner/firma-publica/{id}` (consulta, documento, firmar, rechazar).
- Soporte de prueba local: seeder solo Development (`SembradoFirmaLocal`) y simulador Eclisoft (`tools/EclisoftSimulado`). Guía: `docs/PRUEBA_FIRMA_LOCAL.md`.

## 5. Decisiones tomadas por el usuario
- D-03: API SIN autenticación por ahora. Documentarlo siempre como riesgo.
- Backend incluye Firmas completo, Gestión y fachada `/Gestion/*`.
- Página de firma pública de diseño propio, no réplica del legacy.
- Proyecto independiente de Portal Interno (frontend, backend y SQL Server propios).
- D-26: PDFsharp fijado en 6.2.4 (6.5.1 exigía licencia y rompía `POST /api/equisigner/solicitud`); se añadió `ValidacionPdfPruebas`.
- SMTP: el código fuerza `EnableSsl=true`; no cambiar sin decidirlo.

## 6. Estado actual
**Hecho y verificado**
- Backend: 142 tests en verde, build sin warnings.
- Frontend: 186 tests en verde, build de producción sin warnings.
- Flujo de firma extremo a extremo contra el simulador + SQL Server LocalDB, con Edge automatizado.
- Flujo de Gestión contra LocalDB con curl.

**NO verificado**
- Firma con Eclisoft real.
- Entrega real de correos por SMTP.
- `POST /solicitud` completo por HTTP tras el arreglo de PDFsharp (solo test de validación del PDF).
- Tests contra SQL Server real (los tests usan InMemory: no validan índices filtrados, restricciones ni SQL del ETL).
- Visor de PDF en navegador de escritorio y móvil.
- Portal en navegador contra backend real (solo mock y pruebas de componente).
- ETL contra BD legacy real.

## 7. Pendientes priorizados
1. Credenciales Eclisoft (ambiente de pruebas): URLs por paso, usuario, contraseña, tokens (las da la empresa). Se cargan en `Equisigner.CatalogoCredencial` por user-secrets o variables de entorno, con el seeder de Development.
2. SMTP real con TLS (p. ej. Gmail con contraseña de aplicación).
3. Prueba E2E con servicios reales: crear solicitud, recibir correo, firmar en `/firmar/{guid}`, descargar firmado desde la consulta.
4. Prueba E2E en navegador del portal y de la página de firma contra backend real (p. ej. Playwright).
5. Tests de integración contra SQL Server real (Testcontainers o LocalDB).
6. OTP: el backend no verifica el código; Eclisoft lo genera en el flujo. Sin reenvío ni cuenta atrás. Decidir con Eclisoft real.
7. Autenticación y autorización: decidir SSO empresa u OIDC/JWT genérico; proteger administración, permisos en servidor, límite de intentos y vigencia del enlace público.
8. Cifrar secretos de `CatalogoCredencial` y `Certificado` (hoy texto plano, como el origen).
9. BD de producción: alojamiento, migraciones, migrar datos históricos con ETL o no. Si la BD ya existe, la migración inicial solo se registra en `__EFMigrationsHistory`.
10. Confirmar con producto las suposiciones S-01 a S-12 de `docs/GESTION.md`.
11. Validar servicios externos: Azure Service Bus (pre-firma y reprocesos), gestor documental, CRM, microservicio de clientes, Gotenberg, contrato del webhook (provisional).
12. Diseño final del frontend del portal (hoy shell mínimo; falta aprobación).
13. CI/CD, Docker y observabilidad (nada existe aún).
14. Menores: firma masiva por detalle no cubierta en página pública; eliminar usuario/grupo sin confirmación (igual que origen); tablas sin ordenar; notas desactualizadas en `docs/modulos/`.

Sugeridos para empezar (no dependen de terceros): 4, 5 y 7.

## 8. Cómo ejecutar y probar
```powershell
# Backend (primera vez: dotnet dev-certs https --trust)
cd "C:\Users\Oswaldo\Documents\Proyectos\Equisigner - Seneca\equisigner - Backend"
dotnet run --project src/Equisigner.Api --launch-profile https   # https://localhost:7164, Swagger en /swagger

# Frontend (primera vez: npm install)
cd "C:\Users\Oswaldo\Documents\Proyectos\Equisigner - Seneca\equisigner - Frontend"
npm start                                                        # http://localhost:4200

# Tests
dotnet test Equisigner.slnx
npm test -- --watch=false
```
En Development el backend usa LocalDB, aplica migraciones y siembra el admin `admin@equisigner.example` con 12 solicitudes de ejemplo. Si la API está corriendo, `dotnet test` puede fallar por bloqueo de archivos: detenerla antes.

## 9. Reglas de trabajo
1. Fidelidad funcional primero; no inventar funcionalidades; si algo cambia el comportamiento original, documentarlo.
2. Sin TODO, métodos vacíos ni código incompleto.
3. Sin secretos en repo ni chat (user-secrets o variables de entorno).
4. No `git add` ni `git commit` sin que el usuario lo pida. El backend tiene un commit `first commit` y archivos staged: revisar estado antes de commitear.
5. No modificar el proyecto legacy.
6. Verificar antes de afirmar; informar honestamente lo no verificado.
7. Actualizar este archivo en cada avance.
8. Si preguntan cuánto falta o qué sigue: lista corta, simple, al grano.
9. Responder en español, directo, sin información innecesaria.

## 10. Registro de cambios
- 2026-12-18: creación de este archivo a partir del prompt de contexto de la migración; enlazado desde los README de backend y frontend. Sin cambios de código.
