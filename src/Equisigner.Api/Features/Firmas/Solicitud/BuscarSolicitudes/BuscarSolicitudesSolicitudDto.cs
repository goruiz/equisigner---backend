namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;

/// <summary>Filtros opcionales de busqueda de solicitudes, equivalente al legacy "GetByFilters" / "Buscar/Completo".</summary>
public class BuscarSolicitudesSolicitudDto
{
    public Guid? EstadoId { get; set; }
    public Guid? EntidadId { get; set; }
    public Guid? TipoId { get; set; }
    public string? Identificacion { get; set; }
    public string? Usuario { get; set; }
    public DateTime? FechaIngresoDesde { get; set; }
    public DateTime? FechaIngresoHasta { get; set; }

    /// <summary>Texto libre contenido en el identificador (Guid) de la solicitud, sin distinguir mayúsculas. Opcional.</summary>
    public string? SolicitudIdTexto { get; set; }

    /// <summary>
    /// Restringe el resultado a solicitudes de estas entidades de firma. <c>null</c> = sin restricción;
    /// una lista vacía = ninguna solicitud. Opcional.
    /// </summary>
    public IReadOnlyCollection<Guid>? EntidadIdsPermitidas { get; set; }
}
