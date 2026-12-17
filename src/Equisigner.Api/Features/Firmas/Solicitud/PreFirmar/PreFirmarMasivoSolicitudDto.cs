namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Datos de entrada para pre-firma masiva (multiples firmantes de un SolicitudDetalle),
/// equivalente a <c>ViewModels.FirmarDocumentoMasivo</c> del legacy. Shape plano (no anidado)
/// para conservar el contrato exacto que envia el front Angular.
/// </summary>
public class PreFirmarMasivoSolicitudDto
{
    public int VerificacionOTP { get; set; }
    public required Guid Guid { get; set; }
    public Guid GuidMaestro { get; set; }

    /// <summary>
    /// Id Guid nativo de la Entidad de firma (tabla <c>Equisigner.Entidad</c>), no el IdLegacy
    /// numerico. El front Angular reenvia aqui el mismo Guid recibido en
    /// <c>ObtenerSolicitudPorGuid::Solicitud.Entidad.Id</c>.
    /// </summary>
    public Guid Entidad { get; set; }
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public string? Celular { get; set; }
    public List<byte[]>? Archivo { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? OTP { get; set; }
    public string? PosicionFirma { get; set; }
    public string? Pagina { get; set; }
    public string? Usuario { get; set; }
    public string? Orden { get; set; }
    public int? TipoSolicitud { get; set; }
}
