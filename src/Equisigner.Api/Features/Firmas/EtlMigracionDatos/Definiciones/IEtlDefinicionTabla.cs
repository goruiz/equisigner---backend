namespace Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

/// <summary>
/// Contrato de una definición de tabla dentro del catálogo de migración ETL Equisigner.
/// Cada implementación describe cómo extraer un registro de la tabla legacy (origen) y cómo
/// insertarlo/actualizarlo de forma idempotente en el esquema <c>Equisigner</c> (destino).
/// </summary>
public interface IEtlDefinicionTabla
{
    /// <summary>Orden de ejecución dentro de su fase (para desempate determinístico).</summary>
    int NumeroPaso { get; }

    /// <summary>
    /// Fase topológica de dependencia FK (1 a 5): 1 = catálogos puros sin FKs externas,
    /// 5 = entidades hijas/transaccionales. Ver Docs/11-Plan-Migracion-Unificado.md, sección 3.5.
    /// </summary>
    int Fase { get; }

    /// <summary>Nombre calificado de la tabla legacy de origen (ej. <c>[dbo].[estados]</c>).</summary>
    string NombreTablaOrigen { get; }

    /// <summary>Nombre simple de la tabla destino (sin esquema), ej. <c>Estado</c>.</summary>
    string NombreSimpleDestino { get; }

    /// <summary>Esquema destino, por defecto <c>Equisigner</c>.</summary>
    string EsquemaDestino { get; }

    /// <summary>Nombre calificado de la tabla destino, ej. <c>[Equisigner].[Estado]</c>.</summary>
    string NombreTablaDestino { get; }

    /// <summary>Script de extracción (SELECT) contra la base de datos legacy de origen.</summary>
    string ScriptSelectOrigen { get; }

    /// <summary>Columnas destino a proyectar/insertar, en el orden del script de inserción.</summary>
    IReadOnlyList<string> Columnas { get; }

    /// <summary>Columnas que conforman la clave primaria (o clave natural) usada para idempotencia.</summary>
    IReadOnlyList<string> ColumnasClavePrimaria { get; }

    /// <summary>
    /// Indica si la tabla es transaccional (Fase topológica 4-5): requiere <see cref="ScriptUpsertDestino"/>
    /// porque el mismo registro puede cambiar de estado en ciclos repetidos del ETL. Las tablas de
    /// catálogo (Fase 1-3) usan únicamente <see cref="ScriptInsertDestino"/>.
    /// </summary>
    bool EsTransaccional { get; }

    /// <summary>Consulta de claves ya existentes en destino, usada para poblar la Capa 1 de idempotencia (memoria).</summary>
    string ScriptSelectClavesExistentesDestino { get; }

    /// <summary>
    /// Script de inserción idempotente (<c>IF NOT EXISTS ... INSERT</c>), usado para tablas de catálogo
    /// (no transaccionales) donde un registro nunca cambia una vez migrado.
    /// </summary>
    string ScriptInsertDestino { get; }

    /// <summary>
    /// Script de upsert (<c>MERGE</c>) usado para tablas transaccionales, donde el mismo registro de origen
    /// puede reflejar cambios de estado entre ejecuciones sucesivas del ETL. Nulo para tablas de catálogo.
    /// </summary>
    string? ScriptUpsertDestino { get; }

    /// <summary>Construye la clave de correlación en memoria (Capa 1 de idempotencia) para un registro dado.</summary>
    string ObtenerClaveRegistro(Func<string, object?> obtenerValorColumna);
}
