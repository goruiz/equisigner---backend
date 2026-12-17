# Módulo ETL Migración Datos Equisigner

Módulo de infraestructura (Fase 0) para la migración del sistema legacy **Equisigner** hacia
esta API (Equisigner Backend), bajo el esquema de base de datos `Equisigner`. Implementa un motor ETL con
doble idempotencia (memoria + SQL blindado) que permite ejecutar la migración de forma repetida
sin duplicar registros, siguiendo el enfoque *Strangler Fig* descrito en el plan de migración
unificado de Equisigner.

## Endpoints

Sin autenticación por ahora (ver `docs/DECISIONES.md`).

### `GET /api/equisigner/etl-migracion-datos/diagnostico?nombreTabla=Cliente`

Consulta **solo los conteos de la tabla seleccionada**, sin insertar ni actualizar datos. El nombre
corresponde a la tabla destino, sin esquema. Si se omite `nombreTabla`, conserva el diagnóstico de
todo el catálogo para compatibilidad. Un nombre vacío, desconocido o con esquema devuelve `400`.
La comparación de conteos no garantiza igualdad de contenido ni existencia de archivos en el volumen.

**Respuesta (`ConsultarDiagnosticoEtlRespuestaDto`):**

```json
{
  "fechaInicio": "2025-01-01T00:00:00-05:00",
  "fechaFin": "2025-01-01T00:00:05-05:00",
  "tablas": [
	{
	  "nombreTablaDestino": "[Equisigner].[Cliente]",
	  "detalle": "Origen: 120 registros. Destino: 100 registros."
	}
  ]
}
```

### `POST /api/equisigner/etl-migracion-datos/migrar`

Con `nombreTabla` migra **únicamente esa tabla**, sin ejecutar etapas ni migrar sus dependencias
automáticamente. Requiere autenticación y un token de seguridad adicional. Las tablas relacionadas
deben estar previamente pobladas: en el modo por tabla no se deshabilitan las restricciones del esquema
y los errores de integridad se reportan en `tablas[].errores`.

Si se omite `nombreTabla` (o se envía `null`), se mantiene el modo completo anterior, ordenado por
fase y paso, con `tablasExcluidas` opcional. **No combinar** `nombreTabla` con exclusiones no vacías.
Un nombre vacío, desconocido, con esquema o una combinación incompatible devuelve `400` antes de abrir
conexiones o modificar datos. Las exclusiones también se validan contra el catálogo.

**Solicitud (`MigrarDatosEtlSolicitudDto`):**

```json
{
  "tokenSeguridad": "<GUID secreto configurado en el ambiente>",
  "nombreTabla": "Cliente"
}
```

El token se valida contra `EtlMigracionEquisigner:TokenSeguridad`. Un token no configurado, inválido,
GUID vacío o que no coincida produce `400 Bad Request`. No se genera un token público de ejemplo.

Nombres permitidos (sin distinguir mayúsculas/minúsculas y recortando espacios exteriores):
`Estado`, `Aplicacion`, `Tipo`, `Certificado`, `Cliente`, `CatalogoCredencial`, `UsuarioPortal`,
`Menu`, `UsuarioPortalMenu`, `Entidad`, `Solicitud`, `SolicitudDetalle`, `Documento`. No se admiten
nombres legacy alternativos, SQL ni tablas fuera de ese catálogo.

**Respuesta (`MigrarDatosEtlRespuestaDto`):**

```json
{
  "fechaInicio": "2025-01-01T00:00:00-05:00",
  "fechaFin": "2025-01-01T00:05:00-05:00",
  "tablas": [
	{
	  "nombreTablaDestino": "[Equisigner].[Cliente]",
	  "totalInsertados": 120,
	  "totalActualizados": 0,
	  "totalOmitidos": 0,
	  "errores": []
	}
  ]
}
```

## Configuración requerida

| Clave | Descripción |
|---|---|
| `ConnectionStrings:EquisignerLegacyDatabase` | Cadena de conexión SQL Server hacia la base de datos legacy de Equisigner (origen). |
| `EtlMigracionEquisigner:TokenSeguridad` | GUID secreto no vacío requerido para autorizar `POST /migrar`. |
| `ConnectionStrings:WebApiDatabase` | Conexión destino resuelta por la fábrica. |

En `appsettings.json` ambas claves se versionan con valor vacío, intencionalmente. Configure la conexión real del
origen y un GUID secreto no vacío por ambiente mediante user-secrets (desarrollo) o variables de entorno / gestor de
secretos (QA/producción): `ConnectionStrings__EquisignerLegacyDatabase` y `EtlMigracionEquisigner__TokenSeguridad`.
No versionar contraseñas ni tokens reales (ver `docs/DEPENDENCIAS_EXTERNAS.md`).

Una conexión origen vacía falla explícitamente; el destino continúa usando la conexión ya existente.

## Comportamiento y precauciones

- El endpoint se ejecuta de forma síncrona dentro de la petición, no como trabajo programado.
- `Solicitud` y `SolicitudDetalle` hacen `MERGE`: insertan nuevos y sobrescriben columnas de registros
  existentes con valores legacy. Su contador `totalActualizados` incluye las inserciones del `MERGE`.
- Las demás tablas solo insertan faltantes. `Documento` copia `Base64` desde SQL, no archivos al volumen,
  y omite documentos existentes: no sirve como reparación automática de un archivo perdido.
- El resultado contiene solo la tabla seleccionada. No hay transacción global ni rollback de la carga:
  un `200` puede contener errores por registro; revisar siempre `tablas[].errores`.
- El modo completo conserva la deshabilitación temporal de restricciones del esquema y su revalidación
  al finalizar. No ejecutarlo contra una base en uso sin coordinar una ventana y respaldo.

## Arquitectura interna

- **`Definiciones/IEtlDefinicionTabla.cs` / `EtlDefinicionTabla.cs`**: metadatos de cada tabla, scripts de origen, columnas y scripts de inserción/upsert.
- **`Definiciones/EtlCatalogoTablas.cs`**: agrega las definiciones de los módulos; valida y selecciona por nombre simple destino. Solo el modo completo utiliza su orden por fase/paso.
- **`Servicios/IEtlMigradorServicio.cs` / `EtlMigradorServicio.cs`**: motor ADO.NET; abre el origen configurado y el destino mediante `IFabricaContextoBaseDatos.CrearConexionDapperAsync()`.
- **`ConsultarDiagnostico/`** y **`MigrarDatos/`**: puntos de entrada HTTP y manejadores de consulta/escritura.
