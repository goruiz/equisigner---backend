namespace Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;

/// <summary>Datos para crear un usuario del portal.</summary>
public class CrearUsuarioEntidadSolicitudDto
{
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public int PermisoVisualizacionId { get; set; }
    public bool EstaActivo { get; set; } = true;
}
