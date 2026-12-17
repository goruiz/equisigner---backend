namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <summary>
/// Equivalente a <c>Entidades.CRM.DatosPoliza</c> del legacy (respuesta de
/// <c>IConexionExterna.ConsultarDatosPoliza</c>).
/// </summary>
public class DatosPolizaDto
{
    public string? TipoDocumentoPoliza { get; set; }
    public string? Sucursal { get; set; }
    public string? Ramo { get; set; }
    public string? NumeroPoliza { get; set; }
    public string? NumeroIdpv { get; set; }
    public string? NumeroEndoso { get; set; }
    public string? FechaEmision { get; set; }
    public string? CodigoCliente { get; set; }
}
