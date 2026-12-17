using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;

/// <summary>
/// Equivalente al legacy <c>Solicitud.BuscarUltimoEstadoGuid(Guid)</c>: busca por <c>IdDependiente</c> la
/// solicitud Firmada (6) o Rechazada (5, por IdLegacy) de mayor vigencia, con documentos y cliente.
/// </summary>
public class BuscarUltimoEstadoGuidSolicitudManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    private const long EstadoRechazadoLegacy = 5;
    private const long EstadoFirmadoLegacy = 6;

    public async Task<RespuestaEnvelopeDto<BuscarUltimoEstadoSolicitudDatosDto>> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var solicitud = await dbContext.Solicitudes
                .AsNoTracking()
                .Include(x => x.Estado)
                .Include(x => x.Entidad)
                .Include(x => x.SubEntidad)
                .Where(x => x.IdDependiente == guid
                    && (x.Estado!.IdLegacy == EstadoFirmadoLegacy || x.Estado!.IdLegacy == EstadoRechazadoLegacy)
                    && dbContext.Clientes.Any(c => c.Identificacion == x.Identificacion))
                .OrderByDescending(x => x.FechaVigencia)
                .FirstOrDefaultAsync(cancellationToken);

            if (solicitud is null)
            {
                return new RespuestaEnvelopeDto<BuscarUltimoEstadoSolicitudDatosDto>
                {
                    Codigo = 500,
                    Mensaje = "No se encontraron datos con el código de solicitud",
                    Datos = null
                };
            }

            return new RespuestaEnvelopeDto<BuscarUltimoEstadoSolicitudDatosDto>
            {
                Codigo = 200,
                Mensaje = "Éxito",
                Datos = await BuscarUltimoEstadoSolicitudMapeo.ConstruirAsync(dbContext, almacenDocumentos, solicitud, false, cancellationToken)
            };
        }
        catch (Exception e)
        {
            return new RespuestaEnvelopeDto<BuscarUltimoEstadoSolicitudDatosDto>
            {
                Codigo = 500,
                Mensaje = "Error Consultar Solicitud: " + e.Message,
                Datos = null
            };
        }
    }
}
