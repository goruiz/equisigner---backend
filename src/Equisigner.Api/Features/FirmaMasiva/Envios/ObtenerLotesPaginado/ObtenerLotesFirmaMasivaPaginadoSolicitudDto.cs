namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;

/// <summary>
/// Filtros y paginación (query string) del listado de lotes. Todos son opcionales.
/// </summary>
public sealed class ObtenerLotesFirmaMasivaPaginadoSolicitudDto
{
    public Guid? EntidadId { get; set; }

    /// <summary>
    /// Nombre de <see cref="EstadoLoteFirmaMasiva"/> (sin distinguir mayúsculas).
    /// </summary>
    public string? Estado { get; set; }

    public DateTime? FechaDesde { get; set; }

    /// <summary>
    /// Incluye el día completo.
    /// </summary>
    public DateTime? FechaHasta { get; set; }

    public string? Texto { get; set; }

    /// <summary>
    /// Igual que el resto de listados paginados: menor que 1 → 1.
    /// </summary>
    public int? PageNumber { get; set; }

    /// <summary>
    /// Igual que el resto de listados paginados: menor que 1 → 10. Máximo 100.
    /// </summary>
    public int? PageSize { get; set; }
}
