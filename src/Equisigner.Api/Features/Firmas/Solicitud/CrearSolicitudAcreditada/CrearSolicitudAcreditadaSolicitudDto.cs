namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;

/// <summary>
/// Datos de entrada para generar una solicitud de firma certificada (acreditada/biometrica)
/// contra ECLISOFT Onboarding. A diferencia de <c>CrearSolicitud</c>, exige exactamente un unico archivo.
/// </summary>
public class CrearSolicitudAcreditadaSolicitudDto
{
    /// <summary>Identificador de la entidad de firma.</summary>
    public required Guid EntidadId { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Celular { get; set; }
    public required string Email { get; set; }
    public string? EmailNotificantes { get; set; }

    /// <summary>Unico archivo (PDF) a firmar de forma certificada.</summary>
    public required CrearSolicitudAcreditadaArchivoDto Archivo { get; set; }

    /// <summary>
    /// Si es 1, se envia notificacion
    /// por correo con el enlace de firma (best-effort, no interrumpe la creacion).
    /// </summary>
    public int EnvioLink { get; set; }
}

/// <summary>Contenido del unico archivo aceptado por la firma certificada.</summary>
public class CrearSolicitudAcreditadaArchivoDto
{
    public required byte[] Archivo { get; set; }
    public required string Extension { get; set; }
    public required string Tipo { get; set; }
    public string? Nombre { get; set; }
}
