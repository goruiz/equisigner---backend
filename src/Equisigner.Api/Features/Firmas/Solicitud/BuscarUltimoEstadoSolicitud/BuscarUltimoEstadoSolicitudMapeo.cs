using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>Armado común de la respuesta de los endpoints de último estado.</summary>
public static class BuscarUltimoEstadoSolicitudMapeo
{
    /// <summary>Indica si los bytes corresponden a un PDF (cabecera <c>%PDF</c>).</summary>
    public static bool EsPdf(byte[] contenido) =>
        contenido.Length >= 4 && contenido[0] == '%' && contenido[1] == 'P' && contenido[2] == 'D' && contenido[3] == 'F';

    /// <summary>Completa la solicitud ya proyectada con su cliente y sus documentos.</summary>
    public static async Task<BuscarUltimoEstadoSolicitudRespuestaDto> ConstruirAsync(
        BddEquisignerContext dbContext,
        IAlmacenDocumentos almacenDocumentos,
        BuscarSolicitudUnicaSinDocumentoRespuestaDto solicitud,
        CancellationToken cancellationToken)
    {
        var cliente = await dbContext.Clientes
            .AsNoTracking()
            .Where(c => c.Identificacion == solicitud.Identificacion)
            .Select(c => new BuscarUltimoEstadoClienteDto
            {
                Id = c.Id,
                Identificacion = c.Identificacion,
                Nombres = c.Nombres,
                ApellidoPaterno = c.ApellidoPaterno,
                ApellidoMaterno = c.ApellidoMaterno,
                Provincia = c.Provincia,
                Ciudad = c.Ciudad,
                Direccion = c.Direccion
            })
            .FirstOrDefaultAsync(cancellationToken);

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == solicitud.Id)
            .OrderBy(d => d.FechaCreacion)
            .ToListAsync(cancellationToken);

        var contenidos = new List<byte[]>();
        foreach (var d in documentos)
        {
            var contenido = await d.LeerContenidoAsync(almacenDocumentos, cancellationToken);
            if (contenido is not null)
                contenidos.Add(contenido);
        }

        return new BuscarUltimoEstadoSolicitudRespuestaDto
        {
            Solicitud = solicitud,
            Cliente = cliente,
            Documentos = contenidos.Select(Convert.ToBase64String).ToList(),
            DocumentoValidacion = contenidos.Count > 0 && EsPdf(contenidos[0])
        };
    }
}
