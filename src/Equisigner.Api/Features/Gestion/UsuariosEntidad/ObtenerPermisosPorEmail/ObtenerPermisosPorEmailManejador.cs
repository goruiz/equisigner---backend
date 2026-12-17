using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.ObtenerPermisosPorEmail;

/// <summary>Permiso efectivo de un usuario identificado por correo.</summary>
public class PermisosPorEmailRespuestaDto
{
    public int UsuarioId { get; set; }
    public string Email { get; set; }
    public PermisoVisualizacionRespuestaDto Permiso { get; set; }
}

/// <summary>
/// Resuelve el permiso de un usuario por correo (sin distinguir mayúsculas). Devuelve <c>null</c> (sin permisos) si el correo no
/// corresponde a un usuario existente y activo.
/// </summary>
public class ObtenerPermisosPorEmailManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<PermisosPorEmailRespuestaDto> EjecutarAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ValidacionAppException("El parámetro email es obligatorio.");

        var normalizado = ReglasUsuarioEntidad.NormalizarEmail(email);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        return await db.UsuariosEntidad.AsNoTracking()
            .Where(u => !u.EsEliminado && u.EstaActivo && u.Email.ToLower() == normalizado)
            .Select(u => new PermisosPorEmailRespuestaDto
            {
                UsuarioId = u.Id,
                Email = u.Email,
                Permiso = new PermisoVisualizacionRespuestaDto { Id = u.PermisoVisualizacion.Id, Descripcion = u.PermisoVisualizacion.Descripcion }
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
