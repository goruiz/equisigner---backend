namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>
/// Datos de entrada equivalentes al legacy <c>ViewModels.FirmarDocumento</c> tal como lo consume
/// <c>SolicitudController.Firmar</c> / <c>Modelos/Solicitud.cs::Firmar</c>: contrato publico
/// observado por el front Angular (metodo <c>firma-modelo.service.ts::firmarSolicitud</c>).
/// Los campos Archivo/SignUuid/DocId que el front tambien envia no son leidos por este flujo
/// (el pipeline ECLISOFT interno resuelve los documentos a partir de la Solicitud ya existente).
/// </summary>
public class FirmarSolicitudSolicitudDto
{
    /// <summary>
    /// Selector de credencial de autenticacion ECLISOFT (equivalente a <c>Firma.Autenticar(int otp)</c>
    /// del legacy): 0 usa la credencial "ECLISOFTAUTENTICACION", 1 usa "ECLISOFTAUTENTICACIONOTP".
    /// </summary>
    public int VerificacionOTP { get; set; }

    public required Guid Guid { get; set; }

    /// <summary>Id Guid nativo de la Entidad de firma (tabla <c>Equisigner.Entidad</c>), no el IdLegacy numerico.</summary>
    public required Guid Entidad { get; set; }

    /// <summary>Identificador legacy de la Sub-entidad, opcional.</summary>
    public long? SubEntidadId { get; set; }

    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }

    /// <summary>Correos adicionales a notificar tras la firma (equivalente a <c>datos.EmailNotificantes</c> del legacy).</summary>
    public string? EmailNotificantes { get; set; }
    public string? Celular { get; set; }
    public int? IngresoGestorDocumental { get; set; }

    /// <summary>Pagina del documento donde se ubica la firma, enviada por el front (equivalente a <c>datos.Pagina</c> del legacy).</summary>
    public string? Pagina { get; set; }

    /// <summary>
    /// OTP de verificacion del firmante. El legacy lo persiste en <c>Solicitud.Usuario</c>
    /// (equivalente a <c>solicitud.Usuario = datos.OTP</c> en <c>Modelos/Solicitud.cs::Firmar</c>).
    /// </summary>
    public string? OTP { get; set; }
}
