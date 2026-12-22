namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Elemento del lote enviado a <c>POST /api/equisigner/solicitud/masiva</c> (cuerpo: arreglo raiz).
/// Cada elemento genera un registro de SolicitudDetalle asociado a la solicitud padre.
/// </summary>
public class CrearSolicitudMasivaItemSolicitudDto
{
    public required Guid EntidadId { get; set; }
    public Guid? SolicitudId { get; set; }
    public int? Orden { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public int? EnvioLink { get; set; }

    /// <summary>Documentos PDF; en JSON se envian como cadenas Base64.</summary>
    public List<byte[]> Archivo { get; set; } = [];
    public string? EmailNotificantes { get; set; }
    public Cliente.EditarCliente.EditarClienteSolicitudDto? Cliente { get; set; }
    public string? Usuario { get; set; }
}
