using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>
/// Contenido de <c>datos</c> compatible con el legacy <c>Solicitud/Buscar/Ultimo/Estado</c> y
/// <c>Solicitud/Buscar/Ultimo/Estado/Guid</c> (Solicitud.BuscarEstado / BuscarUltimoEstadoGuid).
/// </summary>
public class BuscarUltimoEstadoSolicitudDatosDto
{
    public Guid SolicitudId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoSolicitudDto Solicitud { get; set; } = new();
    public BuscarUltimoEstadoClienteDto? Cliente { get; set; }

    /// <summary>Contenido de los documentos en Base64 (como el legacy).</summary>
    public List<string> Documentos { get; set; } = [];

    /// <summary>Indica si el primer documento es un PDF valido (cabecera %PDF).</summary>
    public bool DocumentoValidacion { get; set; }
}

/// <summary>Datos del cliente asociado a la identificacion de la solicitud.</summary>
public class BuscarUltimoEstadoClienteDto
{
    public Guid Id { get; set; }
    public string? Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    /// <summary>Fecha disponible en destino para el mapeo del contrato legacy.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime FechaCreacion { get; set; }
}
