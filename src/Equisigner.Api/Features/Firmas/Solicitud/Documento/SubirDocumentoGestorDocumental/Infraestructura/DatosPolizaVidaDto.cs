namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <summary>
/// Equivalente a <c>Entidades.CRM.DatosPolizaVida</c> del legacy (respuesta de
/// <c>IConexionExterna.ConsultarDatosPolizaVida</c>, servicio <c>sp_detalle_poliza_x_idpv</c>).
/// </summary>
public class DatosPolizaVidaDto
{
    public string? ciRucAsegurado { get; set; }
    public string? nombreAsegurado { get; set; }
    public string? tipoAsegurado { get; set; }

    public string? ciRucContratante { get; set; }
    public string? nombreContratante { get; set; }
    public string? tipoContratante { get; set; }

    public string? ciRucBroker { get; set; }
    public string? nombreBroker { get; set; }
    public string? tipoBroker { get; set; }

    public int codigoRamo { get; set; }
    public int endoso { get; set; }

    public string? estado { get; set; }
    public string? estadoPoliza { get; set; }

    public string? fechaEmision { get; set; }

    public string? motivoMovimiento { get; set; }
    public long numeroPoliza { get; set; }

    public string? ramo { get; set; }
    public int sucursal { get; set; }

    public string? tipoMovimiento { get; set; }
    public string? tipoPoliza { get; set; }
}
