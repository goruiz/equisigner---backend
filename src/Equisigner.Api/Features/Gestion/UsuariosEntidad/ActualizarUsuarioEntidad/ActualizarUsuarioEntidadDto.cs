namespace Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;

/// <summary>Actualización parcial: una propiedad <c>null</c> significa "sin cambio".</summary>
public class ActualizarUsuarioEntidadSolicitudDto
{
    public int Id { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public int? PermisoVisualizacionId { get; set; }
    public bool? EstaActivo { get; set; }
}
