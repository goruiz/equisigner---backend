using Equisigner.Features.Firmas.EtlMigracionDatos.Servicios;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.MigrarDatos;

/// <summary>Cuerpo de la solicitud de ejecución del ETL de migración Equisigner.</summary>
public class MigrarDatosEtlSolicitudDto
{
    /// <summary>Token de seguridad (GUID) requerido para autorizar la ejecución de la migración.</summary>
    public required Guid TokenSeguridad { get; set; }

    /// <summary>Nombre simple de la tabla destino (ej. Documento). Si se omite, conserva la migracion completa. No admite esquema ni combinacion con tablasExcluidas.</summary>
    public string? NombreTabla { get; set; }

    /// <summary>
    /// Nombres simples (sin esquema) de tablas destino a excluir de esta ejecución, ej.
    /// <c>["Solicitud", "SolicitudDetalle", "Documento"]</c>. Si es nulo o vacío, se migran todas
    /// las tablas registradas en el catálogo.
    /// </summary>
    public IReadOnlyList<string>? TablasExcluidas { get; set; }
}

/// <summary>Respuesta de la ejecución del ETL de migración Equisigner.</summary>
public class MigrarDatosEtlRespuestaDto
{
    public required DateTime FechaInicio { get; set; }
    public required DateTime FechaFin { get; set; }
    public required IReadOnlyList<MigrarDatosEtlTablaDto> Tablas { get; set; }
}

/// <summary>Resultado de la migración de una tabla individual del catálogo.</summary>
public class MigrarDatosEtlTablaDto
{
    public required string NombreTablaDestino { get; set; }
    public required int TotalInsertados { get; set; }
    public required int TotalActualizados { get; set; }
    public required int TotalOmitidos { get; set; }
    public required IReadOnlyList<string> Errores { get; set; }
}
