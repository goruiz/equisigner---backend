using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

/// <summary>
/// Equivalente a <c>SolicitudDetalle.Buscar</c> del legacy (<c>Buscar/Completo</c>): lista los firmantes
/// por rango de FechaIngreso del detalle, con su solicitud maestra y cliente. Replica la regla del
/// legacy: si no se envia usuario, solo retorna los detalles sin usuario asignado.
/// </summary>
public class BuscarSolicitudDetalleCompletoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<BuscarSolicitudDetalleCompletoRespuestaDto>> EjecutarAsync(BuscarSolicitudDetalleCompletoSolicitudDto filtros)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = from sd in dbContext.SolicitudesDetalle.AsNoTracking()
                       join s in dbContext.Solicitudes.AsNoTracking() on sd.SolicitudId equals s.Id
                       join e in dbContext.EntidadesFirma.AsNoTracking() on s.EntidadId equals e.Id
                       join es in dbContext.Estados.AsNoTracking() on sd.EstadoId equals es.Id
                       join c in dbContext.Clientes.AsNoTracking() on sd.Identificacion equals c.Identificacion
                       where sd.FechaIngreso >= filtros.FechaInicio && sd.FechaIngreso <= filtros.FechaFin
                       select new { sd, s, e, es, c };

        if (filtros.EntidadId.HasValue)
            consulta = consulta.Where(x => x.s.EntidadId == filtros.EntidadId.Value);
        else if (filtros.EntidadLegacy.HasValue)
            consulta = consulta.Where(x => x.e.IdLegacy == filtros.EntidadLegacy.Value);

        if (filtros.EstadoId.HasValue)
            consulta = consulta.Where(x => x.sd.EstadoId == filtros.EstadoId.Value);
        else if (filtros.EstadoLegacy.HasValue)
            consulta = consulta.Where(x => x.es.IdLegacy == filtros.EstadoLegacy.Value);

        if (!string.IsNullOrEmpty(filtros.Identificacion))
            consulta = consulta.Where(x => x.sd.Identificacion == filtros.Identificacion);

        if (!string.IsNullOrEmpty(filtros.Usuario))
        {
            var usuario = filtros.Usuario.ToUpper();
            consulta = consulta.Where(x => x.sd.Usuario != null && x.sd.Usuario.ToUpper() == usuario);
        }
        else
        {
            consulta = consulta.Where(x => x.sd.Usuario == null || x.sd.Usuario == "");
        }

        return await consulta
            .OrderBy(x => x.sd.Orden)
            .Select(x => new BuscarSolicitudDetalleCompletoRespuestaDto
            {
                SolicitudId = x.s.Id,
                SolicitudDetalleId = x.sd.Id,
                SolicitudMaestra = new BuscarSolicitudDetalleCompletoMaestraDto
                {
                    Id = x.s.Id,
                    EntidadId = x.s.EntidadId,
                    Entidad = new EntidadDetalleDto { Id = x.e.Id, Descipcion = x.e.Descripcion, Otp = x.e.Otp },
                    SubEntidadId = x.s.SubEntidadId,
                    Codigo = x.s.Codigo,
                    Identificacion = x.s.Identificacion,
                    Celular = x.s.Celular,
                    Email = x.s.Email,
                    EmailNotificantes = x.s.EmailNotificantes,
                    FechaIngreso = x.s.FechaIngreso,
                    FechaVigencia = x.s.FechaVigencia,
                    IngresoGestorDocumental = x.s.IngresoGestorDocumental,
                    SignUuid = x.s.SignUuid,
                    DocId = x.s.DocId,
                    UrlFirma = x.s.UrlFirma,
                    MotivoRechazo = x.s.MotivoRechazo,
                    SolicitudValida = x.s.SolicitudValida,
                    Usuario = x.s.Usuario ?? string.Empty,
                    FirmanteFirmarP12 = x.s.FirmanteFirmarP12,
                    FirmarP12 = x.s.FirmarP12,
                    Pagina = x.s.Pagina
                },
                Solicitud = new BuscarSolicitudDetalleCompletoDetalleDto
                {
                    Id = x.sd.Id,
                    EstadoId = x.sd.EstadoId,
                    Estado = new EstadoDetalleDto { Id = x.es.Id, Descripcion = x.es.Descripcion },
                    Identificacion = x.sd.Identificacion,
                    Celular = x.sd.Celular,
                    Email = x.sd.Email,
                    EmailNotificantes = x.sd.EmailNotificantes,
                    FechaIngreso = x.sd.FechaIngreso,
                    FechaVigencia = x.sd.FechaVigencia,
                    IngresoGestorDocumental = x.sd.IngresoGestorDocumental,
                    SignUuid = x.sd.SignUuid,
                    DocId = x.sd.DocId,
                    UrlFirma = x.sd.UrlFirma,
                    MotivoRechazo = x.sd.MotivoRechazo,
                    SolicitudValida = x.sd.SolicitudValida,
                    Usuario = x.sd.Usuario == null ? string.Empty : x.sd.Usuario.ToUpper(),
                    Orden = x.sd.Orden,
                    IdDependiente = x.sd.IdDependiente
                },
                Cliente = new BuscarSolicitudDetalleCompletoClienteDto
                {
                    Id = x.c.Id,
                    Identificacion = x.c.Identificacion,
                    Nombres = x.c.Nombres,
                    ApellidoPaterno = x.c.ApellidoPaterno,
                    ApellidoMaterno = x.c.ApellidoMaterno,
                    Provincia = x.c.Provincia,
                    Ciudad = x.c.Ciudad,
                    Direccion = x.c.Direccion
                }
            })
            .ToListAsync();
    }
}
