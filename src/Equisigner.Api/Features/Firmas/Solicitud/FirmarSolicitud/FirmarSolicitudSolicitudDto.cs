namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>
/// Datos de entrada para firmar una solicitud. Los campos Archivo/SignUuid/DocId no se leen: el pipeline ECLISOFT
/// interno resuelve los documentos a partir de la Solicitud ya existente.
/// </summary>
public class FirmarSolicitudSolicitudDto
{
    /// <summary>
    /// Selector de credencial de autenticación ECLISOFT: 0 usa la credencial "ECLISOFTAUTENTICACION",
    /// 1 usa "ECLISOFTAUTENTICACIONOTP".
    /// </summary>
    public int VerificacionOTP { get; set; }

    public required Guid Guid { get; set; }

    /// <summary>Id de la Entidad de firma (tabla <c>Equisigner.Entidad</c>).</summary>
    public required Guid Entidad { get; set; }

    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }

    /// <summary>Correos adicionales a notificar tras la firma.</summary>
    public string? EmailNotificantes { get; set; }
    public string? Celular { get; set; }
    public int? IngresoGestorDocumental { get; set; }

    /// <summary>Página del documento donde se ubica la firma.</summary>
    public string? Pagina { get; set; }

    /// <summary>OTP de verificación del firmante; se persiste en <c>Solicitud.Usuario</c>.</summary>
    public string? OTP { get; set; }
}
