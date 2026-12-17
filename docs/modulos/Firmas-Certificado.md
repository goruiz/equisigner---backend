```markdown
# Módulo Certificado (Fase 7 - Equisigner)

Certificados digitales (`.pfx`) utilizados para firmar documentos, migrado desde el sistema
legacy Equisigner (`Entidades/Certificado.cs`, `Controllers/CertificadoController.cs`).

## Dato sensible — decisión de seguridad

`Clave` (contraseña del certificado) y `Archivo` (binario `VARBINARY(MAX)` del certificado
digital) se migran y almacenan **tal cual el legacy** (texto plano / binario sin cifrar), mismo
criterio temporal aplicado a `CatalogoCredenciales` (ver
`Firmas-CatalogoCredenciales.md`). Decisión
confirmada explícitamente para esta fase de migración; queda pendiente evaluar en una fase
posterior el cifrado de estos campos (Data Protection API) o su traslado a un gestor de secretos
(no incluido en este proyecto).

## Modelo de datos

- **`CertificadoEntidad`** (`[Equisigner].[Certificado]`): `Id` (Guid), `Nombre`
  (`[MaxLength(200)]`), `Clave`, `Acronimo` (`[MaxLength(100)]`), `Archivo` (`byte[]`), más
  auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).
- **`CertificadoCorrelacionIdEntidad`** (`[Equisigner].[CertificadoCorrelacionId]`): mapea el
  `Id` legacy (`long`) con el nuevo `Id` (`Guid`).

## Operaciones

El endpoint legacy `Guardar` (upsert único) se dividió en operaciones CRUD separadas, siguiendo
la convención de este proyecto:

| Operación | Método HTTP | Ruta |
|---|---|---|
| `CrearCertificado` | `POST` | `/api/equisigner/certificado` |
| `EditarCertificado` | `PUT` | `/api/equisigner/certificado/{id}` |
| `EliminarCertificado` (borrado lógico) | `DELETE` | `/api/equisigner/certificado/{id}` |
| `ObtenerCertificadoPorId` | `GET` | `/api/equisigner/certificado/{id}` |
`/api/equisigner/certificado/listar-by-acronimo?acronimo=` (contrato legacy `Gestion/Certificado/ListarByAcronimo`: sobre `{codigo,mensaje,datos:{certificado,base64}}`, siempre HTTP 200) |
| `ObtenerTodosCertificados` | `GET` | `/api/equisigner/certificado` |

`ObtenerTodosCertificados` no incluye `Clave` ni `Archivo` en el listado (datos sensibles); estos
solo se retornan en `ObtenerCertificadoPorId` y `ObtenerCertificadoPorAcronimo`, equivalentes al
`ObtenerDocumento`/`ListarByAcronimo` legacy.

## ETL

Registrado en `EtlCatalogoTablas` como catálogo puro de Fase topológica 1 (sin FKs externas),
igual que `CatalogoCredenciales`. El `Id` (Guid) destino se calcula de forma determinística a
partir del `Id` legacy (hash MD5). Ver `CertificadoEtlDefiniciones.cs`.

## Migración EF Core

`Fase7_Certificado` — aplicada contra la BD `dev`.
```
