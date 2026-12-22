# Módulo CatalogoCredenciales (Equisigner)

Catálogo de credenciales de integraciones externas. Lo consume, entre otros, el módulo `Cliente`. Además del servicio de infraestructura
interno (consumido por otros Manejadores que necesiten resolver una credencial de integración,
ej. sincronización con el microservicio Cliente, clave `MICROSERVICIOSCONSULTARCLIENTE`),
expone un CRUD HTTP completo bajo `/api/equisigner/catalogo-credencial` para su administración.

## Servicio interno

### `ICatalogoCredencialesQueryService`

```csharp
Task<CatalogoCredencialEntidad?> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default);
```

Retorna la credencial activa (`Activo = true`, `EsEliminado = false`) que corresponde al
`Identificador` indicado, o `null` si no existe. Registrado como `Scoped` en
`Features/*/*Module.cs`; se inyecta directamente en el Manejador que lo
necesite (no requiere mediador adicional, según convención del repo).

## Endpoints HTTP (CRUD)

Sin autenticación por ahora (ver `docs/DECISIONES.md`).

| Operación | Método | Ruta | Código éxito | Excepciones |
| :--- | :--- | :--- | :--- | :--- |
| Crear | `POST` | `/api/equisigner/catalogo-credencial` | `201 Created` | `ValidacionAppException` (400) |
| Editar | `PUT` | `/api/equisigner/catalogo-credencial/{id}` | `200 OK` | `ValidacionAppException` (400), `NotFoundAppException` (404) |
| Eliminar | `DELETE` | `/api/equisigner/catalogo-credencial/{id}` | `200 OK` | `NotFoundAppException` (404) |
| ObtenerPorId | `GET` | `/api/equisigner/catalogo-credencial/{id}` | `200 OK` | `NotFoundAppException` (404) |
| ObtenerTodos | `GET` | `/api/equisigner/catalogo-credencial` | `200 OK` | — |

`ObtenerTodos` retorna solo `Id`, `Identificador`, `Entorno` y `Activo` (sin datos sensibles);
usar `ObtenerPorId` para obtener `Url`, `Token`, `Token2`, `Usuario`, `Contrasena` y `Otp`.

## Modelo de datos

- **`CatalogoCredencialEntidad`** (`[Equisigner].[CatalogoCredencial]`): `Id` (Guid), `Url`,
  `Token`, `Token2`, `Usuario`, `Contrasena`, `Otp`, `Identificador` (único, indexado),
  `Entorno`, `PlantillaHtml`, `Activo`, más auditoría (`IAuditable`) y borrado lógico
  (`ISoftDelete`).

## Dato sensible — decisión de seguridad

`Token`, `Token2` y `Contrasena` se almacenan **en texto plano** (`docs/DECISIONES.md`, D-07). Queda pendiente evaluar el cifrado de estos campos
(Data Protection API) o su traslado a un gestor de secretos (por ejemplo Azure Key Vault; no incluido en este proyecto).

## Migraciones

Tabla creada por la migración `Inicial` sobre `BddEquisignerContext` (ver `Infrastructure/Persistence/Migrations/`).
