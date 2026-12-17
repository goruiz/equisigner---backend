using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using static Equisigner.Core.Utilitarios.ConstantesLegacy;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>
/// Datos de entrada para generar una nueva solicitud de firma electronica.
/// Equivalente a <c>ViewModels.GenerarFirma</c> del legacy (Modelos/Solicitud.cs::Generar): los
/// nombres de las propiedades se mantienen identicos a los del legacy para no requerir cambios
/// en las tramas de las aplicaciones que actualmente se integran.
/// La FechaVigencia se calcula automaticamente a partir de EntidadFirmaEntidad.MesesVigencia.
/// </summary>
public class CrearSolicitudSolicitudDto
{
    /// <summary>Identificador legacy (long) de la Entidad; se resuelve a Guid via IdLegacy.</summary>
    public long Entidad { get; set; }

    /// <summary>Identificador Guid de la Entidad (alternativa a Entidad legacy).</summary>
    public Guid? EntidadGuid { get; set; }

    /// <summary>Datos del cliente enviados en la trama (opcional, igual que el legacy).</summary>
    public Cliente.EditarCliente.EditarClienteSolicitudDto? Cliente { get; set; }

    /// <summary>
    /// Identificador legacy (long) de la Sub-entidad; se resuelve a Guid via IdLegacy.
    /// Adicion respecto al legacy (no existe en ViewModels.GenerarFirma) requerida por el
    /// esquema real de produccion, que incluye SubEntidadId (ver SolicitudImplementacion.md).
    /// </summary>
    public long? SubEntidad { get; set; }

    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public int? EnvioLink { get; set; }
    /// <summary>Hasta 10 PDF validos de hasta 20 MB cada uno; en JSON se envian como cadenas Base64.</summary>
    public List<byte[]> Archivo { get; set; } = [];
    public string? EmailNotificantes { get; set; }
    public string? Usuario { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
    public int? Pagina { get; set; }
    /// <summary>
    /// HTML con etiqueta html o body. Si se proporciona, se convierte en un unico PDF para
    /// cualquier entidad y reemplaza Archivo, aunque ambos campos se validan.
    /// Debe enviarse Archivo o ArchivoFormulario.
    /// </summary>
    public string? ArchivoFormulario { get; set; }

    /// <summary>
    /// Adicion respecto al legacy (requerimiento Smart Insurance Hub, 2026-12): webhook opcional que
    /// EquiSigner invoca una sola vez cuando la solicitud se firma. Si no se envia, la solicitud se
    /// procesa igual que antes.
    /// </summary>
    public WebhookConfirmacionFirmaDto WebhookConfirmacionFirma { get; set; }
}
