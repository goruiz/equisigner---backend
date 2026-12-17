using System.Text.Json;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Elemento del lote enviado por el front a <c>POST /api/equisigner/solicitud/masiva</c>
/// (body: arreglo raiz, igual que <c>List&lt;ViewModels.GenerarFirma&gt;</c> del legacy).
/// Equivalente a <c>ViewModels.GenerarSolicitudDetalle</c>: incluye orden y solicitudId.
/// </summary>
public class CrearSolicitudMasivaItemEnvolturaSolicitudDto
{
    /// <summary>Identificador de la entidad: Guid o identificador legacy numerico.</summary>
    public JsonElement? Entidad { get; set; }

    /// <summary>Identificador de la sub-entidad (legacy SubEntidadId): Guid no soportado, solo legacy numerico.</summary>
    public JsonElement? SubEntidadId { get; set; }

    public Guid? SolicitudId { get; set; }
    public int? Orden { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public int? EnvioLink { get; set; }

    /// <summary>Documentos PDF en base64.</summary>
    public List<string>? Archivo { get; set; }

    public string? EmailNotificantes { get; set; }
    public CrearSolicitudMasivaClienteEnvolturaDto? Cliente { get; set; }
    public string? Usuario { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
    public int? Pagina { get; set; }
    public string? ArchivoFormulario { get; set; }
}
