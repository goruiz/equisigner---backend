# Módulo Entidad (Equisigner)

Configuración de entidad de firma (tipo de documento o proceso: textos, parámetros de firma electrónica, vigencia). Módulo de **solo lectura** desde la API.
Las entidades con reglas de negocio propias (fianzas, finiquito, pólizas, rol de pago...) se identifican por su **`Codigo`** (`CodigosCatalogo.Entidades`);
el resto tienen `Codigo` nulo.

La asignación de entidades a grupos y las entidades permitidas por usuario pertenecen al módulo Gestión (ver `docs/GESTION.md`).

## Endpoints

### `GET /api/equisigner/entidad`

Retorna todas las configuraciones de entidad de firma activas (`EsEliminado = false`), incluyendo la `Aplicacion` relacionada.
Sin autenticación por ahora (ver `docs/DECISIONES.md`).

**Respuesta (`ObtenerTodosEntidadesRespuestaDto`):**

```json
[
  {
    "id": "00000000-0000-0000-0000-000000000000",
    "codigo": "FIANZAS",
    "descripcion": "Fianzas",
    "otp": 6,
    "mesesVigencia": 12,
    "clase": 1,
    "subClase": 1,
    "tipoDocumento": "PDF",
    "subirGestorDocumental": 1,
    "tipoDocumentoEnvio": 1,
    "posicionFirma": "1,1",
    "aplicacionId": "00000000-0000-0000-0000-000000000000",
    "aplicacionDescripcion": "portal de administracion de Equisigner"
  }
]
```

## Modelo de datos

- **`EntidadFirmaEntidad`** (`[Equisigner].[Entidad]`): `Id` (Guid), `Codigo` (único cuando no es nulo, máx. 50), `CodigoIntegracion` (numérico, identificador con el
  que los sistemas externos conocen la entidad; nulo si no se integra), `Descripcion`, `Otp` (int?), `TextoContenido`, `TextoAceptacion`, `TextoRechazo`,
  `TextoRecordatorio`, `TextoExpirado` (texto libre), `MesesVigencia`, `Clase`, `SubClase`, `TipoDocumento` (`[MaxLength(250)]`), `SubirGestorDocumental`,
  `TramaSubidaGestorDocumental`, `TramaDescargaGestorDocumental` (texto libre), `TipoDocumentoEnvio`, `PosicionFirma` (`[MaxLength(50)]`),
  FK `AplicacionId (Guid)` → `AplicacionEntidad.Id`, más auditoría (`IAuditable`) y borrado lógico (`ISoftDelete`). Se nombra `EntidadFirmaEntidad`
  para evitar colisión con el nombre del módulo `Entidad`.

## Uso desde el código

- Las solicitudes referencian la entidad por su `Guid` (`entidadId`, `subEntidadId`).
- Las reglas propias de una entidad se evalúan por `entidad.Codigo == CodigosCatalogo.Entidades.X` (p. ej. `Fianzas`, `Finiquito`, `Poliza`).
- El índice único sobre `Codigo` es filtrado (`WHERE [Codigo] IS NOT NULL`): varias entidades pueden no tener código.

## Migraciones

Tabla creada por `Inicial` (ver `Infrastructure/Persistence/Migrations/`).
