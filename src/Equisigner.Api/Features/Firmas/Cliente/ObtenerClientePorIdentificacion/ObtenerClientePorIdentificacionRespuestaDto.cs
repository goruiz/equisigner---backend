namespace Equisigner.Features.Firmas.Cliente.ObtenerClientePorIdentificacion;

/// <summary>Representa los datos de un cliente del catalogo Equisigner.</summary>
public class ObtenerClientePorIdentificacionRespuestaDto
{
    public required Guid Id { get; set; }
    public required string Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}
