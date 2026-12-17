using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.EliminarUsuarioEntidad;

/// <summary>
/// Elimina lógicamente un usuario (<c>EsEliminado</c>). Sus asignaciones a grupos se conservan pero dejan de listarse y de
/// conceder acceso; el correo queda libre para un nuevo alta.
/// </summary>
public class EliminarUsuarioEntidadManejador(IFabricaContextoBaseDatos fabricaContexto, IUsuarioActual usuarioActual)
{
    public async Task EjecutarAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ValidacionAppException("El parámetro id es obligatorio.");

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var usuario = await db.UsuariosEntidad.FirstOrDefaultAsync(u => u.Id == id && !u.EsEliminado, cancellationToken)
            ?? throw new NotFoundAppException($"No existe el usuario con id {id}.");

        usuario.EsEliminado = true;
        usuario.FechaEliminacion = FechaEcuador.Ahora;
        usuario.EliminadoPor = usuarioActual.ObtenerId();
        await db.SaveChangesAsync(cancellationToken);
    }
}
