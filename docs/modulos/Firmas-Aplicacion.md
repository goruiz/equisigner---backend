# Módulo Aplicacion (Equisigner)

Catálogo de aplicaciones cliente de Equisigner (sistemas que crean solicitudes y reciben las redirecciones). Módulo de **solo lectura** desde la API.

## Endpoints

### `GET /api/equisigner/aplicacion`

Retorna todas las aplicaciones activas (`EsEliminado = false`). Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosAplicacionesRespuestaDto`):**

```json
[
  {
    "id": "00000000-0000-0000-0000-000000000000",
    "descripcion": "portal de administracion de Equisigner",
    "urlRedireccion": "https://ejemplo.com",
    "metodos": "GET,POST",
    "activo": true
  }
]
```

## Modelo de datos

- **`AplicacionEntidad`** (`[Equisigner].[Aplicacion]`): `Id` (Guid), `Descripcion`, `UrlRedireccion`, `Metodos`, `Activo`,
  `CodigoIntegracion` (numérico, nulo si la aplicación no se integra con sistemas externos), más auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).
- `CodigoIntegracion` es el identificador de aplicación que reciben los sistemas externos (CRM) en `Redireccion/EnviarRedireccionCrm`; no se expone en este endpoint.
