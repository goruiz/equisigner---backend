# Módulo Cliente (Equisigner)

Clientes de firmas electrónicas. Además del CRUD básico, el módulo unifica en una sola operación de upsert (`EditarCliente`) el alta y la modificación,
y ofrece una operación de negocio (`SincronizarClienteDesdeMicroservicio`) que integra un microservicio externo de clientes.

Usa el módulo `CatalogoCredenciales`, del que consume la credencial con identificador `MICROSERVICIOSCONSULTARCLIENTE` (opcional, ver abajo).

## Modelo de datos

- **`ClienteEntidad`** (`[Equisigner].[Cliente]`): `Id` (Guid), `Identificacion` (único, indexado, máx. 20), `Nombres`, `ApellidoPaterno`, `ApellidoMaterno`,
  `Provincia`, `Ciudad`, `Direccion` (máx. 200 cada uno), más auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`).
  Los valores por defecto (`"..."`, `"PICHINCHA"`, `"QUITO"`) se aplican en el `Manejador` de `EditarCliente`, no en la entidad.

## Operaciones

| Operación | Método/Ruta |
|---|---|
| `ObtenerClientePorIdentificacion` | `GET /api/equisigner/cliente/{identificacion}` |
| `ObtenerTodosClientes` | `GET /api/equisigner/cliente` |
| `EditarCliente` | `PUT /api/equisigner/cliente` |
| `SincronizarClienteDesdeMicroservicio` | `POST /api/equisigner/cliente/sincronizar-microservicio` |

### `EditarCliente` (upsert)

Busca por `Identificacion`; si existe, actualiza; si no, inserta. Aplica los valores por defecto (`Nombres`/`ApellidoPaterno`/`ApellidoMaterno`/`Direccion` → `"..."`,
`Provincia` → `"PICHINCHA"`, `Ciudad` → `"QUITO"` cuando vienen vacíos).

### `SincronizarClienteDesdeMicroservicio`

1. Busca la credencial `MICROSERVICIOSCONSULTARCLIENTE` con `ICatalogoCredencialesQueryService`.
2. Si la credencial existe y tiene `Url`, consulta el microservicio por identificación con `IClienteMicroservicioClient` (POST con `Authorization: Bearer {Token}` si hay token).
3. Combina los datos campo a campo, en este orden de preferencia: microservicio, cliente ya existente en la base local y datos recibidos en la trama (`solicitud.Cliente`).
4. Persiste el resultado con la misma lógica de upsert de `EditarClienteManejador` (inyectado directamente, sin mediador).

**El microservicio es una fuente de enriquecimiento, no un requisito.** Si la credencial no existe o no tiene `Url`, o si la llamada falla
(`HttpRequestException`, `TaskCanceledException` o respuesta que no es JSON), el manejador registra un aviso en el log y continúa con los datos locales o recibidos;
si no hay ninguno, el cliente se crea con los valores por defecto. Cuando el microservicio responde con código `"500"`, el cliente HTTP devuelve `null` y se aplica el mismo camino.

## Infraestructura de integración externa

- **`IClienteMicroservicioClient`** / **`ClienteMicroservicioClient`** (`src/Equisigner.Api/Features/Firmas/Cliente/Infraestructura/`): encapsula la llamada HTTP al
  microservicio externo (POST con los parámetros que éste exige, no un GET simple por identificación) usando `IHttpClientFactory`, con cabeceras por solicitud
  (`Accept: application/json`, `User-Agent: Equisigner`). Aísla la integración del manejador de negocio.
- **`ClienteMicroservicioRespuestaDto`**: DTO de respuesta del microservicio (`cli_nombre`, `cli_apellido1`, `cli_apellido2`, `cli_dir_detalle`, `cli_dir_cod_prov`, `cli_dir_cod_ciudad`).

## Migraciones

Tablas creadas por la migración `Inicial` sobre `BddEquisignerContext` (ver `Infrastructure/Persistence/Migrations/`).
