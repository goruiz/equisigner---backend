using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

/// <summary>
/// Equivalente al legacy <c>SolicitudDetalle.BuscarGui(Guid)</c> (Modelos/SolicitudDetalle.cs): retorna la solicitud
/// maestra (con Entidad), el detalle del firmante y sus documentos. Igual que el legacy, el Estado del detalle
/// corresponde al Estado de la solicitud padre (join Estado.Id = Solicitud.EstadoId).
/// </summary>
public class ObtenerSolicitudDetallePorGuidManejador(IFabricaContextoBaseDatos fabricaContexto, Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos)
{
    public async Task<ObtenerSolicitudDetallePorGuidRespuestaDto?> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var detalle = await dbContext.SolicitudesDetalle
            .AsNoTracking()
            .Include(sd => sd.Solicitud!).ThenInclude(s => s.Entidad)
            .Include(sd => sd.Solicitud!).ThenInclude(s => s.Estado)
            .FirstOrDefaultAsync(sd => sd.Id == id && sd.Solicitud != null, cancellationToken);

        if (detalle?.Solicitud is null)
            return null;

        var s = detalle.Solicitud;

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudDetalleId == id)
            .ToListAsync(cancellationToken);

        var contenidos = new Dictionary<Guid, byte[]?>();
        foreach (var d in documentos)
            contenidos[d.Id] = await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.LeerContenidoAsync(d, almacenDocumentos, cancellationToken);

        return new ObtenerSolicitudDetallePorGuidRespuestaDto
        {
            SolicitudId = s.Id,
            SolicitudDetalleId = detalle.Id,
            SolicitudMaestra = new SolicitudDetalleDto
            {
                Id = s.Id,
                EstadoId = s.EstadoId,
                EntidadId = s.EntidadId,
                Entidad = s.Entidad is null ? null : new EntidadDetalleDto
                {
                    Id = s.Entidad.Id,
                    Descipcion = s.Entidad.Descripcion,
                    Otp = s.Entidad.Otp
                },
                SubEntidadId = s.SubEntidadId,
                Codigo = s.Codigo,
                Identificacion = s.Identificacion,
                Celular = s.Celular,
                Email = s.Email,
                EmailNotificantes = s.EmailNotificantes,
                FechaIngreso = s.FechaIngreso,
                FechaVigencia = s.FechaVigencia,
                IngresoGestorDocumental = s.IngresoGestorDocumental,
                SignUuid = s.SignUuid,
                DocId = s.DocId,
                UrlFirma = s.UrlFirma,
                MotivoRechazo = s.MotivoRechazo,
                SolicitudValida = s.SolicitudValida,
                Usuario = s.Usuario,
                IdDependiente = s.IdDependiente,
                FirmanteFirmarP12 = s.FirmanteFirmarP12,
                FirmarP12 = s.FirmarP12,
                Pagina = s.Pagina
            },
            Solicitud = new SolicitudDetalleFirmanteDto
            {
                Id = detalle.Id,
                EstadoId = detalle.EstadoId,
                Estado = s.Estado is null ? null : new EstadoDetalleDto
                {
                    Id = s.Estado.Id,
                    Descripcion = s.Estado.Descripcion
                },
                Identificacion = detalle.Identificacion,
                Celular = detalle.Celular,
                Email = detalle.Email,
                EmailNotificantes = detalle.EmailNotificantes,
                FechaIngreso = detalle.FechaIngreso,
                FechaVigencia = detalle.FechaVigencia,
                IngresoGestorDocumental = detalle.IngresoGestorDocumental,
                SignUuid = detalle.SignUuid,
                DocId = detalle.DocId,
                UrlFirma = detalle.UrlFirma,
                MotivoRechazo = detalle.MotivoRechazo,
                SolicitudValida = detalle.SolicitudValida,
                Usuario = detalle.Usuario,
                Orden = detalle.Orden
            },
            Documentos = documentos.Select(d => new DocumentoDetalleFirmanteDto
            {
                Id = d.Id,
                SolicitudId = d.SolicitudId,
                SolicitudDetalleId = d.SolicitudDetalleId,
                Nombre = d.Nombre,
                Extension = d.Extension,
                Tipo = d.Tipo,
                Base64 = contenidos[d.Id] is null ? null : Convert.ToBase64String(contenidos[d.Id]!)
            }).ToList()
        };
    }
}
