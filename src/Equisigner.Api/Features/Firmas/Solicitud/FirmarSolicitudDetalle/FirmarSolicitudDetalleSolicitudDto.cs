namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

/// <summary>
/// Datos de entrada para firmar el detalle (firmante) de una solicitud masiva.
/// </summary>
public class FirmarSolicitudDetalleSolicitudDto
{
    /// <summary>Selector de credencial ECLISOFT: 0 usa "ECLISOFTAUTENTICACION", 1 usa "ECLISOFTAUTENTICACIONOTP".</summary>
    public int VerificacionOTP { get; set; }

    /// <summary>Id del detalle de solicitud a firmar (documentos origen).</summary>
    public required Guid Guid { get; set; }

    /// <summary>Id de la solicitud maestra a la que pertenece el detalle.</summary>
    public required Guid GuidMaestro { get; set; }

    /// <summary>Id de la Entidad de firma.</summary>
    public required Guid Entidad { get; set; }

    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public string? Celular { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? Pagina { get; set; }
    public string? OTP { get; set; }
    public string? Usuario { get; set; }

    /// <summary>Orden del firmante; define la posicion de la firma en el documento (1 a 27).</summary>
    public required string Orden { get; set; }
}
