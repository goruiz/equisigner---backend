using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>
/// Datos de entrada para generar una nueva solicitud de firma electronica.
/// La FechaVigencia se calcula automaticamente a partir de <c>EntidadFirmaEntidad.MesesVigencia</c>.
/// </summary>
public class CrearSolicitudSolicitudDto
{
    /// <summary>Identificador de la entidad de firma (tipo de documento/proceso).</summary>
    public required Guid EntidadId { get; set; }

    /// <summary>Identificador de la sub-entidad de firma (opcional).</summary>
    public Guid? SubEntidadId { get; set; }

    /// <summary>Datos del cliente (opcionales): se usan si el microservicio de clientes no los conoce.</summary>
    public Cliente.EditarCliente.EditarClienteSolicitudDto? Cliente { get; set; }

    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }

    /// <summary>1 para enviar por correo el enlace de firma al crear la solicitud.</summary>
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
    /// Webhook opcional que Equisigner invoca una sola vez cuando la solicitud se firma.
    /// Si no se envia, la solicitud se procesa sin webhook.
    /// </summary>
    public WebhookConfirmacionFirmaDto? WebhookConfirmacionFirma { get; set; }
}
