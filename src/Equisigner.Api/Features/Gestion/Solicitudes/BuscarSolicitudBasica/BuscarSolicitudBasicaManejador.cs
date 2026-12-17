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
    public async Task<BuscarSolicitudUnicaSinDocumentoDatosDto> EjecutarAsync(string guid, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(guid, out var id))
            throw new ValidacionAppException("El parámetro guid no tiene un formato válido.");

        var porDependiente = await buscarSinDocumento.EjecutarAsync(id, cancellationToken);
        if (porDependiente is { Codigo: 200, Datos: not null })
            return porDependiente.Datos;

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var idDependiente = await db.Solicitudes.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => (Guid?)s.IdDependiente)
            .FirstOrDefaultAsync(cancellationToken);

        if (idDependiente is null)
            return null;

        var porId = await buscarSinDocumento.EjecutarAsync(idDependiente.Value, cancellationToken);
        return porId is { Codigo: 200, Datos: not null } ? porId.Datos : null;
    }
}
