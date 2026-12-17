# Modulo Cliente (Fase 3 - Equisigner)

Cliente de firmas electronicas migrado desde el sistema legacy Equisigner. A diferencia de
`Estado`/`Aplicacion` (Fase 1) y `CatalogoCredenciales` (Fase 2), este modulo **no es de solo
lectura simple**: unifica la logica duplicada `Guardar`/`Modificar` del legacy en una unica
operacion de upsert (`EditarCliente`) y agrega una operacion de negocio no-CRUD
(`SincronizarClienteDesdeMicroservicio`) que integra un microservicio externo.

**Prerrequisito:** modulo `CatalogoCredenciales` (Fase 2), ya migrado, del cual se consume la
credencial con identificador `MICROSERVICIOSCONSULTARCLIENTE`.

## Modelo de datos

- **`ClienteEntidad`** (`[Equisigner].[Cliente]`): `Id` (Guid), `Identificacion` (unico,
  indexado, max 20), `Nombres`, `ApellidoPaterno`, `ApellidoMaterno`, `Provincia`, `Ciudad`,
  `Direccion` (max 200 cada uno), mas auditoria (`IAuditable`) y borrado logico (`ISoftDelete`).
  El saneamiento de valores por defecto que el legacy aplicaba en los setters de la entidad
  (`"..."`, `"PICHINCHA"`, `"QUITO"`) se traslada al `Manejador` de `EditarCliente`, no a la
  entidad.
- **`ClienteCorrelacionIdEntidad`** (`[Equisigner].[ClienteCorrelacionId]`): mapea el `Id`
  legacy (`long`) con el nuevo `Id` (`Guid`).

## Operaciones

| Operacion | Metodo/Ruta | Equivalente legacy |
|---|---|---|
| `ObtenerClientePorIdentificacion` | `GET /api/equisigner/cliente/{identificacion}` | `Buscar(identificacion)` |
| `ObtenerTodosClientes` | `GET /api/equisigner/cliente` | `BuscarCompleto()` |
| `EditarCliente` | `PUT /api/equisigner/cliente` | `Guardar(cliente)` / `Modificar(cliente)` (unificados) |
| `SincronizarClienteDesdeMicroservicio` | `POST /api/equisigner/cliente/sincronizar-microservicio` | `ConsultaMicroservicio(generar)` |

### `EditarCliente` (upsert unificado)

En el legacy, `Guardar` y `Modificar` tenian logica practicamente identica (mismo upsert por
`Identificacion`). Se unifican aqui en una sola operacion que busca por `Identificacion`; si
existe, actualiza; si no, inserta. Aplica el saneamiento de valores por defecto
(`Nombres`/`ApellidoPaterno`/`ApellidoMaterno`/`Direccion` -> `"..."`, `Provincia` ->
`"PICHINCHA"`, `Ciudad` -> `"QUITO"` cuando vienen vacios).

### `SincronizarClienteDesdeMicroservicio`

Equivalente a `ConsultaMicroservicio` del legacy:

1. Obtiene la credencial `MICROSERVICIOSCONSULTARCLIENTE` via
   `ICatalogoCredencialesQueryService` (modulo `CatalogoCredenciales`, Fase 2).
2. Consulta el microservicio externo por identificacion via
   `IClienteMicroservicioClient` (infraestructura, usa `IHttpService`).
3. Si el microservicio responde codigo `"500"`, hace fallback a los datos ya existentes en la
   BD local para esa identificacion.
4. Persiste el resultado combinado via la misma logica de upsert de `EditarClienteManejador`
   (inyectado directamente, sin mediador adicional).

## Infraestructura de integracion externa

- **`IClienteMicroservicioClient`** / **`ClienteMicroservicioClient`**
  (`src/Equisigner.Api/Features/Firmas/Cliente/Infraestructura/`): encapsula la llamada HTTP al
  microservicio externo (equivalente a `Utilitarios/SolicitudREST.Post` del legacy), usando el
  `IHttpService` generico ya existente en el repo. Aisla la integracion externa del Manejador
  de negocio.
- **`ClienteMicroservicioRespuestaDto`**: DTO de respuesta del microservicio externo
  (`cli_nombre`, `cli_apellido1`, `cli_apellido2`, `cli_dir_detalle`, `cli_dir_cod_prov`,
  `cli_dir_cod_ciudad`), equivalente a `Entidades/Microservicio/Cliente.cs` del legacy.

## ETL

Las definiciones ETL de este modulo estan en `ClienteEtlDefiniciones.cs` y se registran
automaticamente en `EtlCatalogoTablas` (Fase 1 topologica: catalogo puro, sin FKs externas en
BD; la dependencia con `CatalogoCredenciales` es unicamente de negocio en tiempo de ejecucion).
El `Id` destino se calcula de forma deterministica con `HASHBYTES('MD5', ...)` sobre el `Id`
legacy, igual que en los modulos [Estado](../Estado/EstadoImplementacion.md),
[Aplicacion](../Aplicacion/AplicacionImplementacion.md) y
[CatalogoCredenciales](../CatalogoCredenciales/CatalogoCredencialesImplementacion.md).

## Migraciones

Tablas creadas por la migracion EF Core `Fase3_Cliente` sobre `BddEquisignerContext` (ver
`Infrastructure/Persistence/Migrations/`).
