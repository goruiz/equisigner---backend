using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>
/// Equivalente al legacy <c>Solicitud.BuscarEstado(identificacion, entidad, subEntidad)</c>: busca la
/// solicitud de mayor vigencia por identificacion y entidad (IdLegacy), reintentando con la identificacion
/// corregida (RUC/cedula con o sin sufijo 001). Siempre responde con el sobre legacy.
/// </summary>
public class BuscarUltimoEstadoSolicitudManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    public async Task<BuscarUltimoEstadoSobreLegacyDto> EjecutarAsync(
        string identificacion, long entidad, long? subEntidad, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            async Task<SolicitudEntidad?> BuscarAsync(string id)
            {
                var consulta = dbContext.Solicitudes
                    .AsNoTracking()
                    .Include(x => x.Estado)
                    .Include(x => x.Entidad).ThenInclude(e => e!.Aplicacion)
                    .Include(x => x.SubEntidad)
                    .Where(x => x.Identificacion == id
                        && x.Entidad!.IdLegacy == entidad
                        && dbContext.Clientes.Any(c => c.Identificacion == x.Identificacion));

                consulta = subEntidad.HasValue && subEntidad.Value > 0
                    ? consulta.Where(x => x.SubEntidad!.IdLegacy == subEntidad.Value)
                    : consulta.Where(x => x.SubEntidadId == null || x.SubEntidad!.IdLegacy == 0);

                return await consulta.OrderByDescending(x => x.FechaVigencia).FirstOrDefaultAsync(cancellationToken);
            }

            var solicitud = await BuscarAsync(identificacion);
            if (solicitud is null)
            {
                var corregida = identificacion.EndsWith("001") && identificacion.Length > 10
                    ? identificacion[..^3]
                    : $"{identificacion}001";
                solicitud = await BuscarAsync(corregida);
            }

            if (solicitud is null)
            {
                return new BuscarUltimoEstadoSobreLegacyDto
                {
                    Codigo = 500,
                    Mensaje = "No se encontraron datos con el código de solicitud",
                    Datos = null
                };
            }

            var datos = await BuscarUltimoEstadoSolicitudMapeo.ConstruirAsync(dbContext, almacenDocumentos, solicitud, true, cancellationToken);
            return new BuscarUltimoEstadoSobreLegacyDto
            {
                Codigo = 200,
                Mensaje = "Éxito",
                Datos = BuscarUltimoEstadoSolicitudMapeo.ConstruirLegacy(datos, solicitud)
            };
        }
        catch (Exception e)
        {
            return new BuscarUltimoEstadoSobreLegacyDto
            {
                Codigo = 500,
                Mensaje = "Error Consultar Solicitud: " + e.Message,
                Datos = null
            };
        }
    }
}
