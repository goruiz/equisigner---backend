# Módulo UsuarioPortal (Equisigner)

## Origen legacy
Subdominio de autenticación/navegación del portal administrativo (ver el plan de migración del sistema legacy):

- `dbo.Usuario` (`Id bigint identity`, `Nombre`, `Email`, `rol varchar(500)`, `Estado bit`, `Fecha datetimeoffset`). 18 filas en producción.
- `dbo.Menu` (`Id int identity`, `Acronimo`, `Descipcion`, `Icono`, `Ruta`, `Orden int`). 5 filas en producción (`SM`, `SO`, `CR`, `QR`, `US`).
- `dbo.UsuarioMenu` (`Id bigint identity`, `MenuId` FK → `Menu`, `UsuarioId` FK → `Usuario`, `Estado bit`, `Fecha datetimeoffset`), tabla puente N:M.

Este subdominio es independiente de la autorización a nivel de datos/entidades de firma
(Grupo/Entidad), no navegación de UI. Se nombra `UsuarioPortal` para evitar colisión de nombres
con otros conceptos de usuario del producto y con `UsuarioEntidad` (módulo Gestión, Fase B).

## Destino
Esquema `Equisigner`:

- `UsuarioPortal` (`Id` Guid, `Nombre`, `Email`, `Rol`, `Activo`, auditoría, soft-delete) + `UsuarioPortalCorrelacionId`.
- `Menu` (`Id` Guid, `Acronimo`, `Descripcion`, `Icono`, `Ruta`, `Orden`, auditoría, soft-delete) + `MenuCorrelacionId`.
- `UsuarioPortalMenu` (tabla puente: `UsuarioPortalId` FK, `MenuId` FK, `Activo`, auditoría, soft-delete) + `UsuarioPortalMenuCorrelacionId`.

## ETL
- Fase topológica 1: `UsuarioPortal` y `Menu` (catálogos puros, sin FKs salientes propias).
- Fase topológica 3: `UsuarioPortalMenu` (relación, depende de `UsuarioPortal` y `Menu`).

Los `Id` destino se calculan de forma determinista con `HASHBYTES('MD5', ...)` a partir del `Id`
legacy de cada tabla, incluyendo en la relación un recálculo de los Ids de ambos lados
(`UsuarioPortal_<UsuarioId>`, `Menu_<MenuId>`) para evitar joins de correlación adicionales.

Definido en `UsuarioPortalEtlDefiniciones.cs`, `MenuEtlDefiniciones.cs` y
`UsuarioPortalMenuEtlDefiniciones.cs`, registrados en `EtlCatalogoTablas.cs`.

## Endpoints
- `GET /api/equisigner/usuario-portal/` → lista completa de usuarios del portal.
- `GET /api/equisigner/usuario-portal/{usuarioPortalId}/menu` → menús asignados (activos, no eliminados) a un usuario, ordenados por `Orden`.
- `POST /api/equisigner/usuario-portal/verificar` → verifica un usuario del portal por `Email`;
  si no existe lo crea (auto-provisioning, replica el legacy `Usuario.Verificar`) asignándole por
  defecto el menú `SolicitudDetalle` (`ConstantesLegacy.Menu.SolicitudDetalle`), y retorna sus
  menús asignados.
- `GET /api/equisigner/menu/` → catálogo completo de menús, ordenado por `Orden`.

## Pendiente
- Operaciones de escritura (crear/actualizar/eliminar usuario, asignar menús): **fuera de
  alcance por decisión del usuario**; se mantiene solo lectura (más el auto-provisioning en
  `Verificar`) como en el legacy.
