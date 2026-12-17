namespace Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosEntidad;

/// <summary>Filtros opcionales del listado paginado de usuarios (texto = "contiene", sin distinguir mayúsculas).</summary>
public class BuscarUsuariosEntidadSolicitudDto
{
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public bool? EstaActivo { get; set; }
}
