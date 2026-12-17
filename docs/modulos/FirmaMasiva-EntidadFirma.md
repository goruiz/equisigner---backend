# EntidadFirma de Firma Masiva

## Propósito

Expone el catálogo de tipos de documento habilitados para el asistente de Firma Masiva. En Equisigner, cada fila de `Entidad` representa un tipo de documento; el catálogo muestra únicamente entidades no eliminadas que tienen una configuración activa y válida en `Equisigner.ConfiguracionFirmaMasiva`.

La configuración persistente contiene `EntidadId`, `Activo`, `RutaEntrada`, `GuardarFirmadosEnSalida`, `RutaSalida`, auditoría (`FechaCreacion`, `CreadoPor`, `FechaModificacion`, `ModificadoPor`) y borrado lógico (`EsEliminado`, `FechaEliminacion`, `EliminadoPor`). La tabla tiene el índice único filtrado `UX_ConfiguracionFirmaMasiva_EntidadId` sobre configuraciones no eliminadas y el check constraint `CK_ConfiguracionFirmaMasiva_RutaSalida`, que obliga a informar `RutaSalida` cuando se guardan firmados en salida.

La raíz de archivos permanece en appsettings por ambiente mediante `FIRMA_MASIVA:Raiz` o `FIRMA_MASIVA:Raiz_linux`. La implementación de configuración consulta la tabla mediante `IConfiguracionFirmaMasiva`, por lo que la futura evolución de almacenamiento queda aislada de los endpoints.

## Alta de un tipo de documento

El `Id` de `Entidad` puede variar entre ambientes. Debe buscarse por `IdLegacy` o por descripción en cada ambiente y utilizar el GUID encontrado para la configuración.

Ejemplo para Formulario 107:

```sql
INSERT INTO [Equisigner].[ConfiguracionFirmaMasiva]
(
    [Id], [EntidadId], [Activo], [RutaEntrada],
    [GuardarFirmadosEnSalida], [RutaSalida], [FechaCreacion], [CreadoPor],
    [EsEliminado]
)
VALUES
(
    NEWID(),
    'CB935E88-6C5F-4D95-C815-5B0AB5C7D715',
    1,
    'formulario107/IN',
    1,
    'formulario107/OUT',
    SYSDATETIME(),
    '00000000-0000-0000-0000-000000000000',
    0
);
```

Sustituir el GUID del ejemplo por el `EntidadId` localizado en el ambiente destino.

## Endpoints

### Listar entidades de firma

```http
GET /api/firma-masiva/entidades?buscar={texto}
```

El resultado excluye registros eliminados, entidades sin descripción y entidades sin configuración activa y válida. Si no existen entidades habilitadas, devuelve `[]` sin consultar la base.

### Obtener una entidad por identificador

```http
GET /api/firma-masiva/entidades/{id}
```

Devuelve `404 Not Found` cuando la entidad no existe, está eliminada, está inactiva o no tiene una configuración válida de Firma Masiva. El contrato JSON del detalle no cambia.

Los identificadores `Guid` del backend corresponden al tipo `Guid` del frontend y no deben representarse como identificadores numéricos.

___

# Resumen de respuestas HTTP

| Método | Ruta | Código | Descripción |
|---|---|---:|---|
| `GET` | `/api/firma-masiva/entidades` | `200` | Catálogo de entidades activas y configuradas. |
| `GET` | `/api/firma-masiva/entidades/{id}` | `200` | Detalle de una entidad habilitada. |
| `GET` | `/api/firma-masiva/entidades/{id}` | `404` | Entidad inexistente, eliminada, inactiva o no configurada. |
