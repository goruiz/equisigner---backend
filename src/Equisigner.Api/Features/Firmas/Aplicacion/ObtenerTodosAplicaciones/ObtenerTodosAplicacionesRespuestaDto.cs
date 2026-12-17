namespace Equisigner.Features.Firmas.Aplicacion.ObtenerTodosAplicaciones;

/// <summary>Representa una aplicación del catálogo Equisigner.</summary>
public class ObtenerTodosAplicacionesRespuestaDto
{
    public required Guid Id { get; set; }
    public required string Descripcion { get; set; }
    public string? UrlRedireccion { get; set; }
    public string? Metodos { get; set; }
    public required bool Activo { get; set; }
}
