namespace Equisigner.Features.Firmas.CatalogoCredenciales.Crear;

/// <summary>Datos de entrada para crear una nueva credencial de integracion externa.</summary>
public class CrearCatalogoCredencialSolicitudDto
{
    public string? Url { get; set; }
    public string? Token { get; set; }
    public string? Token2 { get; set; }
    public string? Usuario { get; set; }
    public string? Contrasena { get; set; }
    public string? Otp { get; set; }
    public required string Identificador { get; set; }
    public string? Entorno { get; set; }
    public string? PlantillaHtml { get; set; }
    public bool Activo { get; set; } = true;
}
