namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Datos de entrada para pre-firmar una solicitud de forma asincrona, equivalente al legacy
/// <c>ViewModels.FirmarDocumento</c> encolado en Azure Service Bus. Se conservan todos los
/// campos del legacy (incluso los no usados internamente) para no romper el contrato con
/// el front Angular que ya envia este payload completo.
/// </summary>
public class PreFirmarSolicitudDto
{
    public int VerificacionOTP { get; set; }
    public required Guid Guid { get; set; }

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
