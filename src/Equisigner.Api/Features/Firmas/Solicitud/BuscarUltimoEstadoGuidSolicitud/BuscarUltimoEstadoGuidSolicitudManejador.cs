using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;

/// <summary>
/// Busca por <c>IdDependiente</c> la solicitud Firmada o Rechazada de mayor vigencia, con documentos y cliente.
/// Lanza <see cref="NotFoundAppException"/> si no hay resultado.
/// </summary>
public class BuscarUltimoEstadoGuidSolicitudManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    private static readonly string[] CodigosEstadoFinal = [CodigosCatalogo.Estados.Firmado, CodigosCatalogo.Estados.Rechazado];

    public async Task<BuscarUltimoEstadoSolicitudRespuestaDto> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitud = await dbContext.Solicitudes
            .AsNoTracking()
            .Where(s => s.IdDependiente == guid
                && CodigosEstadoFinal.Contains(s.Estado!.Codigo)
                && dbContext.Clientes.Any(c => c.Identificacion == s.Identificacion))
            .OrderByDescending(s => s.FechaVigencia)
            .Select(BuscarSolicitudUnicaSinDocumentoManejador.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException("No se encontró una solicitud firmada o rechazada con el código indicado.");

        return await BuscarUltimoEstadoSolicitudMapeo.ConstruirAsync(dbContext, almacenDocumentos, solicitud, cancellationToken);
    }
}
