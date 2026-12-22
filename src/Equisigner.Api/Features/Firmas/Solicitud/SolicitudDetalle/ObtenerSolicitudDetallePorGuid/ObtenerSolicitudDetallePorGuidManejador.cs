using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

/// <summary>
/// Devuelve la solicitud maestra (con su entidad), el detalle del firmante y sus documentos.
/// Lanza <see cref="NotFoundAppException"/> si el firmante no existe.
/// </summary>
public class ObtenerSolicitudDetallePorGuidManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    public async Task<ObtenerSolicitudDetallePorGuidRespuestaDto> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var sd = await dbContext.SolicitudesDetalle
            .AsNoTracking()
            .Include(x => x.Estado)
            .FirstOrDefaultAsync(x => x.Id == id && x.SolicitudId != null, cancellationToken)
            ?? throw new NotFoundAppException("No se encontró el firmante con el código indicado.");

        var solicitudMaestra = await dbContext.Solicitudes
            .AsNoTracking()
            .Where(s => s.Id == sd.SolicitudId)
            .Select(BuscarSolicitudUnicaSinDocumentoManejador.Proyeccion)
            .FirstAsync(cancellationToken);

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudDetalleId == id)
            .ToListAsync(cancellationToken);

        var detalleDocumentos = new List<DocumentoDetalleFirmanteDto>(documentos.Count);
        foreach (var d in documentos)
        {
            var contenido = await d.LeerContenidoAsync(almacenDocumentos, cancellationToken);
            detalleDocumentos.Add(new DocumentoDetalleFirmanteDto
            {
                Id = d.Id,
                SolicitudId = d.SolicitudId,
                SolicitudDetalleId = d.SolicitudDetalleId,
                Nombre = d.Nombre,
                Extension = d.Extension,
                Tipo = d.Tipo,
                Base64 = contenido is null ? null : Convert.ToBase64String(contenido)
            });
        }

        return new ObtenerSolicitudDetallePorGuidRespuestaDto
        {
            SolicitudMaestra = solicitudMaestra,
            Detalle = new SolicitudDetalleFirmanteDto
            {
                Id = sd.Id,
                EstadoId = sd.EstadoId,
                Estado = sd.Estado is null ? null : new BuscarSolicitudUnicaSinDocumentoEstadoDto
                {
                    Id = sd.Estado.Id,
                    Codigo = sd.Estado.Codigo,
                    Descripcion = sd.Estado.Descripcion
                },
                Identificacion = sd.Identificacion,
                Celular = sd.Celular,
                Email = sd.Email,
                EmailNotificantes = sd.EmailNotificantes,
                FechaIngreso = sd.FechaIngreso,
                FechaVigencia = sd.FechaVigencia,
                IngresoGestorDocumental = sd.IngresoGestorDocumental,
                SignUuid = sd.SignUuid,
                DocId = sd.DocId,
                UrlFirma = sd.UrlFirma,
                MotivoRechazo = sd.MotivoRechazo,
                SolicitudValida = sd.SolicitudValida,
                Usuario = sd.Usuario,
                Orden = sd.Orden
            },
            Documentos = detalleDocumentos
        };
    }
}
