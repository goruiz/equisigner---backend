using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>Última solicitud encontrada con su cliente y sus documentos (compartida por las dos búsquedas de último estado).</summary>
public class BuscarUltimoEstadoSolicitudRespuestaDto
{
    public BuscarSolicitudUnicaSinDocumentoRespuestaDto Solicitud { get; set; } = new();
    public BuscarUltimoEstadoClienteDto? Cliente { get; set; }

    /// <summary>Contenido de los documentos en Base64.</summary>
    public List<string> Documentos { get; set; } = [];

    /// <summary>Indica si el primer documento es un PDF válido (cabecera %PDF).</summary>
    public bool DocumentoValidacion { get; set; }
}

/// <summary>Datos del cliente asociado a la identificación de la solicitud.</summary>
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
}
