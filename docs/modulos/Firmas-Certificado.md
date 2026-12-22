# Módulo Certificado (Equisigner)

Certificados digitales (`.pfx`) utilizados para firmar documentos.

## Dato sensible — decisión de seguridad

`Clave` (contraseña del certificado) y `Archivo` (binario `VARBINARY(MAX)` del certificado digital) se almacenan **sin cifrar**
(`docs/DECISIONES.md`, D-07), mismo criterio que `CatalogoCredenciales` (ver `Firmas-CatalogoCredenciales.md`). Queda pendiente evaluar el cifrado de estos campos
(Data Protection API) o su traslado a un gestor de secretos (no incluido en este proyecto). Como además no hay autenticación (D-03),
`GET /api/equisigner/certificado/por-acronimo` y `GET /api/equisigner/certificado/{id}` devuelven la clave a cualquier cliente de la red: protegerlos al habilitar autenticación.

## Modelo de datos

- **`CertificadoEntidad`** (`[Equisigner].[Certificado]`): `Id` (Guid), `Nombre` (`[MaxLength(200)]`), `Clave`, `Acronimo` (`[MaxLength(100)]`),
  `Archivo` (`byte[]`), más auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).

## Operaciones

| Operación | Método HTTP | Ruta |
|---|---|---|
| `CrearCertificado` | `POST` | `/api/equisigner/certificado` |
| `EditarCertificado` | `PUT` | `/api/equisigner/certificado/{id}` |
| `EliminarCertificado` (borrado lógico) | `DELETE` | `/api/equisigner/certificado/{id}` |
| `ObtenerCertificadoPorId` | `GET` | `/api/equisigner/certificado/{id}` |
| `ObtenerCertificadoPorAcronimo` | `GET` | `/api/equisigner/certificado/por-acronimo?acronimo=` |
| `ObtenerTodosCertificados` | `GET` | `/api/equisigner/certificado` |

`ObtenerCertificadoPorAcronimo` devuelve el certificado activo directamente (sin sobre): `{ id, nombre, clave, acronimo, activo, fechaCreacion, archivoBase64 }`;
404 si no existe un certificado activo con ese acrónimo.

`ObtenerTodosCertificados` no incluye `Clave` ni `Archivo` en el listado (datos sensibles); estos solo se retornan en `ObtenerCertificadoPorId` y `ObtenerCertificadoPorAcronimo`.

## Migraciones

Tabla creada por la migración `Inicial`.
