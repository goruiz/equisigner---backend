using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

/// <summary>
/// Equivalente al legacy <c>Solicitud.ObtenerPorGuid(Guid)</c> (Modelos/Solicitud.cs): retorna
/// el detalle completo de una solicitud de firma, incluyendo la descripcion de su Estado,
/// Entidad, SubEntidad y Tipo.
/// </summary>
public class ObtenerSolicitudPorGuidManejador(IFabricaContextoBaseDatos fabricaContexto, Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos)
{
    public async Task<ObtenerSolicitudPorGuidDatosDto?> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitud = await dbContext.Solicitudes
            .AsNoTracking()
            .Include(s => s.Estado)
            .Include(s => s.Entidad)
            .Include(s => s.SubEntidad)
            .Include(s => s.Tipo)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (solicitud is null)
            return null;

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == id)
            .ToListAsync(cancellationToken);

        var contenidos = new Dictionary<Guid, byte[]?>();
        foreach (var d in documentos)
            contenidos[d.Id] = await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.LeerContenidoAsync(d, almacenDocumentos, cancellationToken);

        return new ObtenerSolicitudPorGuidDatosDto
        {
            SolicitudId = solicitud.Id,
            Solicitud = new SolicitudDetalleDto
            {
                Id = solicitud.Id,
                EstadoId = solicitud.EstadoId,
                Estado = solicitud.Estado is null ? null : new EstadoDetalleDto
                {
                    Id = solicitud.Estado.Id,
                    Descripcion = solicitud.Estado.Descripcion
                },
                EntidadId = solicitud.EntidadId,
                Entidad = solicitud.Entidad is null ? null : new EntidadDetalleDto
                {
                    Id = solicitud.Entidad.Id,
                    Descipcion = solicitud.Entidad.Descripcion,
                    Otp = solicitud.Entidad.Otp
                },
                SubEntidadId = solicitud.SubEntidadId,
                SubEntidadDescripcion = solicitud.SubEntidad?.Descripcion,
                TipoId = solicitud.TipoId,
                TipoDescripcion = solicitud.Tipo?.Descripcion,
                Usuario = solicitud.Usuario,
                IdDependiente = solicitud.IdDependiente,
                Codigo = solicitud.Codigo,
                Identificacion = solicitud.Identificacion,
                Celular = solicitud.Celular,
                Email = solicitud.Email,
                EmailNotificantes = solicitud.EmailNotificantes,
                FechaIngreso = solicitud.FechaIngreso,
                FechaVigencia = solicitud.FechaVigencia,
                IngresoGestorDocumental = solicitud.IngresoGestorDocumental,
                DescripcionIngresoGestorDocumental = solicitud.DescripcionIngresoGestorDocumental,
                SignUuid = solicitud.SignUuid,
                DocId = solicitud.DocId,
                UrlFirma = solicitud.UrlFirma,
                MotivoRechazo = solicitud.MotivoRechazo,
                SolicitudValida = solicitud.SolicitudValida,
                Pagina = solicitud.Pagina,
                FirmarP12 = solicitud.FirmarP12,
                FirmanteFirmarP12 = solicitud.FirmanteFirmarP12
            },
            Documentos = documentos.Select(d => new SolicitudDocumentoDetalleDto
            {
                Id = d.Id,
                Nombre = d.Nombre,
                Extension = d.Extension,
                Tipo = d.Tipo,
                Base64 = contenidos[d.Id] is null ? null : Convert.ToBase64String(contenidos[d.Id]!)
            }).ToList()
        };
    }
}
