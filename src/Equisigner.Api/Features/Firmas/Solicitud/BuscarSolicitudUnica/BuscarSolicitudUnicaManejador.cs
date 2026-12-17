using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

/// <summary>
/// Equivalente al legacy <c>Solicitud.BuscarIdUnico(Guid)</c>: reutiliza la busqueda por <c>IdDependiente</c>
/// y agrega <c>documentos</c> como lista de cadenas Base64 (como el legacy), reutilizando <see cref="DescargarDocumentoManejador"/>.
/// Siempre responde con el sobre legacy (codigo 500 cuando no hay resultado o ocurre un error).
/// </summary>
public class BuscarSolicitudUnicaManejador(
    BuscarSolicitudUnicaSinDocumentoManejador manejadorSinDocumento,
    IFabricaContextoBaseDatos fabricaContexto,
    DescargarDocumentoManejador manejadorDescarga)
{
    public async Task<RespuestaEnvelopeDto<BuscarSolicitudUnicaDatosDto>> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        try
        {
            var basica = await manejadorSinDocumento.EjecutarAsync(guid, cancellationToken);

            if (basica.Codigo != 200 || basica.Datos is null)
            {
                return new RespuestaEnvelopeDto<BuscarSolicitudUnicaDatosDto>
                {
                    Codigo = basica.Codigo,
                    Mensaje = basica.Mensaje,
                    Datos = null
                };
            }

            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var documentos = await dbContext.Documentos
                .AsNoTracking()
                .Where(d => d.SolicitudId == basica.Datos.SolicitudId && d.Activo)
                .OrderByDescending(d => d.FechaCreacion)
                .ToListAsync(cancellationToken);

            var listaDocumentos = new List<string>();
            foreach (var d in documentos)
            {
                var (contenido, _, _) = await manejadorDescarga.EjecutarAsync(d.Id);
                if (contenido is not null)
                    listaDocumentos.Add(Convert.ToBase64String(contenido));
            }

            return new RespuestaEnvelopeDto<BuscarSolicitudUnicaDatosDto>
            {
                Codigo = 200,
                Mensaje = basica.Mensaje,
                Datos = new BuscarSolicitudUnicaDatosDto
                {
                    SolicitudId = basica.Datos.SolicitudId,
                    Solicitud = basica.Datos.Solicitud,
                    Documentos = listaDocumentos
                }
            };
        }
        catch (Exception e)
        {
            return new RespuestaEnvelopeDto<BuscarSolicitudUnicaDatosDto>
            {
                Codigo = 500,
                Mensaje = "Error Consultar Solicitud: " + e.Message,
                Datos = null
            };
        }
    }
}
