# Qué es Equisigner

Es un sistema de **firma electrónica de documentos**. Una empresa de seguros lo usa para que sus clientes firmen documentos (por ejemplo, pólizas o contratos) sin ir en persona.

## Qué hace el sistema (el backend)
1. **Crea solicitudes de firma.** Recibe un documento PDF y los datos del cliente (identificación, correo, celular) y genera una solicitud.
2. **Envía el documento a firmar.** El cliente recibe un enlace por correo o celular y firma con un proveedor externo (Eclisoft).
3. **Sigue el estado de cada solicitud.** Por ejemplo, pendiente, firmada, rechazada, anulada o fallida.
4. **Guarda el documento firmado** y avisa a otros sistemas (CRM, gestor documental) cuando se firma.
5. **Permite firmas masivas.** Se carga un Excel con muchos clientes y se envían todas las solicitudes de una vez.
6. **Guarda los datos de apoyo.** Clientes, certificados, credenciales de las integraciones y entidades (las empresas o áreas para las que se firma).

## Qué hacía el módulo del Portal Interno (el frontend)
Era la **pantalla de consulta y administración** para el personal interno. Tiene tres partes:
- **Consulta de solicitudes.** Se buscan solicitudes por identificación, estado, entidad o fechas, y se descargan los PDF.
- **Usuarios.** Se define quién puede entrar y con qué permiso: Administrador (ve todo) o Visualizador (solo lo suyo).
- **Grupos.** Se agrupan entidades y usuarios, de modo que un Visualizador solo vea las solicitudes de las entidades de sus grupos.

## En una frase
El backend **gestiona las firmas electrónicas**, y el módulo del portal es la **pantalla interna para consultarlas y controlar quién puede verlas**.
