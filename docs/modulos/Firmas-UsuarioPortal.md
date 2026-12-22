# Módulo UsuarioPortal (Equisigner)

Subdominio de acceso y navegación del portal administrativo/interno: usuarios del portal, opciones de menú y la asignación de menús a usuarios.
Es independiente de la autorización a nivel de datos (grupos y entidades, módulo Gestión). Se nombra `UsuarioPortal` para evitar colisión con
`UsuarioEntidad` (módulo Gestión).

## Modelo de datos
Esquema `Equisigner`:

- `UsuarioPortal` (`Id` Guid, `Nombre`, `Email`, `Rol`, `Activo`, auditoría, borrado lógico).
- `Menu` (`Id` Guid, `Acronimo`, `Descripcion`, `Icono`, `Ruta`, `Orden`, auditoría, borrado lógico).
- `UsuarioPortalMenu` (tabla puente: `UsuarioPortalId` FK, `MenuId` FK, `Activo`, auditoría, borrado lógico).

## Endpoints
- `GET /api/equisigner/usuario-portal` → lista completa de usuarios del portal.
- `GET /api/equisigner/usuario-portal/{usuarioPortalId}/menu` → menús asignados (activos, no eliminados) a un usuario, ordenados por `Orden`.
- `POST /api/equisigner/usuario-portal/verificar` → verifica un usuario del portal por `Email`; si no existe lo crea (auto-provisión) asignándole por defecto
  el menú con acrónimo `SolicitudDetalle`, y retorna sus menús asignados.
- `PUT /api/equisigner/usuario-portal/{id}` → modifica el nombre y el rol de un usuario existente.
- `PATCH /api/equisigner/usuario-portal/{id}/estado` → alterna Activo/Inactivo.
- `POST /api/equisigner/usuario-portal/{id}/menu` → asigna una opción de menú a un usuario.
- `DELETE /api/equisigner/usuario-portal/menu/{id}` → desasigna (borrado lógico) una opción de menú.
- `GET /api/equisigner/menu` → catálogo completo de menús, ordenado por `Orden`.

No hay operaciones de alta ni de baja de usuarios fuera de la auto-provisión de `verificar`.
