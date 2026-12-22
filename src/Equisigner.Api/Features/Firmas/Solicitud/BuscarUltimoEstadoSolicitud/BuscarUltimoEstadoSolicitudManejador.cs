using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>
/// Busca la solicitud de mayor vigencia por identificación, entidad y sub-entidad (opcional), reintentando con la
/// identificación corregida (RUC/cédula con o sin sufijo 001). Lanza <see cref="NotFoundAppException"/> si no hay resultado.
/// </summary>
public class BuscarUltimoEstadoSolicitudManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    public async Task<BuscarUltimoEstadoSolicitudRespuestaDto> EjecutarAsync(
        string identificacion, Guid entidadId, Guid? subEntidadId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        Task<BuscarSolicitudUnicaSinDocumentoRespuestaDto?> BuscarAsync(string id) =>
            dbContext.Solicitudes
                .AsNoTracking()
                .Where(s => s.Identificacion == id
                    && s.EntidadId == entidadId
                    && s.SubEntidadId == subEntidadId
                    && dbContext.Clientes.Any(c => c.Identificacion == s.Identificacion))
                .OrderByDescending(s => s.FechaVigencia)
                .Select(BuscarSolicitudUnicaSinDocumentoManejador.Proyeccion)
                .FirstOrDefaultAsync(cancellationToken);

        var solicitud = await BuscarAsync(identificacion);
        if (solicitud is null)
        {
            var corregida = identificacion.EndsWith("001") && identificacion.Length > 10
                ? identificacion[..^3]
                : $"{identificacion}001";
            solicitud = await BuscarAsync(corregida);
        }

        if (solicitud is null)
            throw new NotFoundAppException("No se encontraron solicitudes para la identificación y entidad indicadas.");

        return await BuscarUltimoEstadoSolicitudMapeo.ConstruirAsync(dbContext, almacenDocumentos, solicitud, cancellationToken);
    }
}
