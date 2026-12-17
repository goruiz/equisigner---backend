namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Datos del cliente enviados por el front dentro de cada elemento del lote masivo
/// (equivalente a <c>Entidades.Cliente</c> del legacy; todos los campos son opcionales).
/// </summary>
public class CrearSolicitudMasivaClienteEnvolturaDto
{
    public string? Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}
