namespace Equisigner.Features.Firmas.EtlMigracionDatos.Servicios;

/// <summary>Resultado agregado de la migración de una tabla del catálogo ETL.</summary>
public class EtlResultadoTabla
{
    public required string NombreTablaDestino { get; init; }
    public int TotalLeidosOrigen { get; init; }
    public int TotalInsertados { get; set; }
    public int TotalActualizados { get; set; }
    public int TotalOmitidos { get; set; }
    public List<string> Errores { get; } = [];
}

/// <summary>Resultado de una ejecución completa del ETL sobre todo el catálogo (o un subconjunto).</summary>
public class EtlResultadoEjecucion
{
    public DateTime FechaInicio { get; init; }
    public DateTime FechaFin { get; set; }
    public List<EtlResultadoTabla> Resultados { get; } = [];
}

/// <summary>
/// Servicio motor del ETL de migración Equisigner. Ejecuta la extracción desde la base legacy y la
/// inserción/upsert idempotente en el esquema <c>Equisigner</c>, usando ADO.NET puro (no EF Core) para
/// evitar el overhead de change-tracking en migraciones masivas. Ver Docs/11-Plan-Migracion-Unificado.md,
/// sección 3.5, para el detalle de las reglas de robustez (doble idempotencia, manejo seguro de FKs, etc.).
/// </summary>
public interface IEtlMigradorServicio
{
    /// <summary>
    /// Cuenta registros de origen y destino de la tabla indicada o del catalogo completo,
    /// sin realizar ninguna escritura.
    /// </summary>
    /// <param name="nombreTabla">Nombre simple destino; nulo consulta todo el catalogo.</param>
    /// <param name="cancellationToken">Cancelacion de la consulta.</param>
    Task<EtlResultadoEjecucion> ConsultarDiagnosticoAsync(string? nombreTabla = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Migra la tabla indicada o todas las tablas del catalogo. Solo la ejecucion completa
    /// utiliza el orden de fases; se conservan las reglas de insercion/upsert de cada definicion.
    /// </summary>
    /// <param name="tablasExcluidas">
    /// Nombres simples (sin esquema) de tablas destino a excluir de la ejecución, ej.
    /// <c>["Solicitud", "SolicitudDetalle", "Documento"]</c>. Si es nulo o vacío, se migran todas
    /// las tablas registradas en el catálogo.
    /// </param>
    /// <param name="nombreTabla">Nombre simple destino; al indicarlo migra solo esa tabla y mantiene las restricciones activas.</param>
    /// <param name="cancellationToken">Cancelacion de la migracion.</param>
    Task<EtlResultadoEjecucion> MigrarTodoAsync(
        IReadOnlyList<string>? tablasExcluidas = null,
        string? nombreTabla = null,
        CancellationToken cancellationToken = default);
}
