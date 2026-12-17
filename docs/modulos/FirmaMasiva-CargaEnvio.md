# Carga de envíos de Firma Masiva

## Propósito

Este módulo implementa la descarga de la plantilla Excel, la consulta de la carpeta única de entrada y la validación previa de una carga para Firma Masiva. La validación no persiste nada, no mueve ni modifica archivos.

## Configuración persistente

La configuración por entidad se almacena en `Equisigner.ConfiguracionFirmaMasiva`. La raíz de archivos continúa configurándose por ambiente en `FIRMA_MASIVA` dentro de appsettings:

- `Raiz`: raíz efectiva en Windows.
- `Raiz_linux`: raíz efectiva en Linux o contenedor.
- `MaxFilasExcel`: máximo de filas con datos del Excel.

`ConfiguracionFirmaMasiva` contiene `EntidadId`, `Activo`, `RutaEntrada`, `GuardarFirmadosEnSalida`, `RutaSalida`, auditoría y borrado lógico. Tiene un índice único filtrado `UX_ConfiguracionFirmaMasiva_EntidadId` sobre `EntidadId` para registros no eliminados lógicamente y el check constraint `CK_ConfiguracionFirmaMasiva_RutaSalida`, que exige `RutaSalida` cuando `GuardarFirmadosEnSalida` es verdadero.

`RutaEntrada` y `RutaSalida` son rutas relativas a la raíz, pueden tener varios segmentos separados por `/` o `\` y no pueden contener rutas absolutas, `.` ni `..`. Solo las configuraciones activas y válidas habilitan la entidad en el catálogo y en la carga.

La estructura de entrada es única por entidad:

```text
{Raiz}/{RutaEntrada}/
├── 1712345678.pdf
└── 0912345678.pdf
```

La API no crea carpetas. Si la raíz no es accesible responde `No se puede acceder a la carpeta de Firma Masiva`; si IN no existe, responde `No existe la carpeta de entrada del tipo de documento ({RutaEntrada})`.

## Alta de un tipo de documento

El `EntidadId` puede variar entre ambientes. Debe buscarse la entidad en cada ambiente por `IdLegacy` o por descripción antes de insertar la configuración.

Ejemplo para Formulario 107, reemplazando el `EntidadId` por el GUID encontrado en el ambiente destino:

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

## Endpoints

### Descargar plantilla

`GET /api/firma-masiva/carga/plantilla`

Devuelve `plantilla-firma-masiva.xlsx` con las hojas `Datos` e `Instrucciones`. Las columnas, en orden, son:

| Columna | Obligatoria | Máximo |
|---|---|---:|
| `IDENTIFICACION` | Sí | 20 |
| `NOMBRES` | Sí | |
| `CORREO` | Sí | 200 |
| `CELULAR` | Sí | 20 |
| `ARCHIVO` | No | |
| `CORREO_COPIA` | No | 200 |
| `CODIGO` | No | |

Las obligatorias van en negrita. `IDENTIFICACION` y `CELULAR` se generan con formato de texto para conservar ceros iniciales.

### Consultar entrada

`GET /api/firma-masiva/carga/entrada?entidadId={guid}`

Devuelve la ruta relativa, la cantidad de PDFs directos de IN y la fecha de modificación más reciente, o `null` si no hay PDFs:

```json
{
  "rutaEntrada": "formulario107/IN",
  "cantidadPdf": 5,
  "fechaModificacion": "2026-11-03T15:30:00"
}
```

### Validar carga

`POST /api/firma-masiva/carga/validar`

Recibe `multipart/form-data` con `EntidadId` y `Archivo` (`.xlsx` no vacío). Los PDFs se leen directamente desde IN y la respuesta incluye `rutaEntrada`.

La operación es estrictamente de solo lectura: no persiste nada, no crea, no mueve, no renombra ni modifica archivos.

Si al Excel le falta alguna columna obligatoria (`IDENTIFICACION`, `NOMBRES`, `CORREO`, `CELULAR`) responde 400 con `Faltan las columnas obligatorias: {columnas}`.

#### Límites de EquiSigner

En el paso ④ cada fila `Listo` se enviará con `CrearSolicitudManejador` del módulo Firmas. Para que una fila no quede `Listo` y falle recién al enviarse, la validación aplica por adelantado las reglas de `src/Equisigner.Api/Features/Firmas/Solicitud/Crear/CrearSolicitudValidador.cs`. Los valores están replicados en `ValidarCarga/LimitesFirmaMasiva.cs` (no se referencia el validador de Firmas); si esas reglas cambian, deben actualizarse ahí:

| Constante | Valor | Regla en `CrearSolicitudValidador` |
|---|---:|---|
| `MaxIdentificacion` | 20 | `Identificacion` máximo 20 |
| `MaxCorreo` | 200 | `Email` máximo 200 |
| `MaxCelular` | 20 | `Celular` obligatorio, máximo 20 |
| `MaxTamanoPdfBytes` | 20 MB | cada archivo máximo 20 MB |

#### Observaciones de datos

Todas marcan la fila como `DatosInvalidos`, con la misma prioridad de estados que el resto (`Duplicado` prevalece sobre `DatosInvalidos`):

| Observación | Condición |
|---|---|
| `IDENTIFICACION es obligatoria` | Vacía |
| `IDENTIFICACION supera 20 caracteres` | Más de 20 caracteres |
| `NOMBRES es obligatorio` | Vacío |
| `CORREO no tiene un formato válido` | Vacío o distinto de `usuario@dominio.ext` (p. ej. `juan@gmail`, puntos seguidos, tildes o varios correos en la celda) |
| `CORREO supera 200 caracteres` | Más de 200 caracteres |
| `CELULAR es obligatorio` | Vacío |
| `CELULAR no tiene un formato válido` | No son solo dígitos (se admite un `+` inicial) |
| `CELULAR supera 20 caracteres` | Más de 20 caracteres |
| `CORREO_COPIA no tiene un formato válido: {valor}` | Informado y no cumple la misma regla que `CORREO` |
| `CORREO_COPIA supera 200 caracteres` | Más de 200 caracteres |
| `El PDF supera el tamaño máximo de 20 MB` | La fila tiene un único PDF asignado y pesa más de 20 MB. El PDF sigue apareciendo en `archivoPdf` para identificarlo |

Antes de validar el celular se quitan espacios y guiones; el valor que se devuelve en `celular` es el normalizado (`099-123 4567` → `0991234567`). Los límites de longitud se miden sobre el valor normalizado.

El manejador lista la carpeta IN con nombre y tamaño de cada PDF (`ArchivoPdfEntrada`) y se lo pasa a `ValidadorCruceFirmaMasiva`, que no accede al sistema de archivos.

#### Respuesta

Cada elemento de `filas` incluye `fila`, `identificacion`, `nombres`, `correo`, `celular`, `correoCopia`, `codigo`, `archivoPdf`, `estado` y `observaciones`.

## Pendiente del paso ④

La confirmación y el envío se implementarán posteriormente. Ese paso deberá mover los PDFs enviados a `PROCESADOS/{lote}`, guardar los firmados en `OUT/{año}/{lote}` cuando corresponda y bloquear envíos simultáneos para una misma entidad.
