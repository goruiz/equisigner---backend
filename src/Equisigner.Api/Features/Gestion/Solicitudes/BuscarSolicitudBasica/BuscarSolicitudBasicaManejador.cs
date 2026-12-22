using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Solicitudes.BuscarSolicitudBasica;

/// <summary>
/// Detalle básico de una solicitud a partir de su guid. El guid se interpreta primero como <c>IdDependiente</c> (identificador del sistema
/// satélite, como en el flujo de notificaciones) y, si no hay coincidencia, como el id de la solicitud. Delega en
/// <see cref="BuscarSolicitudUnicaSinDocumentoManejador"/>. Devuelve <c>null</c> si no existe.
/// </summary>
public class BuscarSolicitudBasicaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    BuscarSolicitudUnicaSinDocumentoManejador buscarSinDocumento)
{
    public async Task<BuscarSolicitudUnicaSinDocumentoRespuestaDto> EjecutarAsync(string guid, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(guid, out var id))
            throw new ValidacionAppException("El parámetro guid no tiene un formato válido.");

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var idDependiente = await db.Solicitudes.AsNoTracking()
            .Where(s => s.IdDependiente == id || s.Id == id)
            .OrderBy(s => s.IdDependiente == id ? 0 : 1)
            .Select(s => (Guid?)s.IdDependiente)
            .FirstOrDefaultAsync(cancellationToken);

        return idDependiente is null ? null : await buscarSinDocumento.EjecutarAsync(idDependiente.Value, cancellationToken);
    }
}
