using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

/// <summary>
/// Busca por <c>IdDependiente</c> la solicitud con mayor vigencia, sin documentos.
/// Lanza <see cref="NotFoundAppException"/> si no existe ninguna.
/// </summary>
public class BuscarSolicitudUnicaSinDocumentoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<BuscarSolicitudUnicaSinDocumentoRespuestaDto> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Solicitudes
            .AsNoTracking()
            .Where(s => s.IdDependiente == guid)
            .OrderByDescending(s => s.FechaVigencia)
            .Select(Proyeccion)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException("No se encontró ninguna solicitud con el código indicado.");
    }

    /// <summary>Proyección de una solicitud a su DTO con estado y entidad; compartida con otros casos de uso.</summary>
    public static readonly Expression<Func<SolicitudEntidad, BuscarSolicitudUnicaSinDocumentoRespuestaDto>> Proyeccion = s => new BuscarSolicitudUnicaSinDocumentoRespuestaDto
            {
                Id = s.Id,
                EstadoId = s.EstadoId,
                Estado = s.Estado == null ? null : new BuscarSolicitudUnicaSinDocumentoEstadoDto
                {
                    Id = s.Estado.Id,
                    Codigo = s.Estado.Codigo,
                    Descripcion = s.Estado.Descripcion
                },
                EntidadId = s.EntidadId,
                Entidad = s.Entidad == null ? null : new BuscarSolicitudUnicaSinDocumentoEntidadDto
                {
                    Id = s.Entidad.Id,
                    Descripcion = s.Entidad.Descripcion,
                    Otp = s.Entidad.Otp,
                    TextoContenido = s.Entidad.TextoContenido,
                    TextoAceptacion = s.Entidad.TextoAceptacion,
                    TextoRechazo = s.Entidad.TextoRechazo,
                    TextoRecordatorio = s.Entidad.TextoRecordatorio,
                    TextoExpirado = s.Entidad.TextoExpirado,
                    MesesVigencia = s.Entidad.MesesVigencia,
                    Clase = s.Entidad.Clase,
                    SubClase = s.Entidad.SubClase,
                    TipoDocumento = s.Entidad.TipoDocumento,
                    SubirGestorDocumental = s.Entidad.SubirGestorDocumental,
                    TipoDocumentoEnvio = s.Entidad.TipoDocumentoEnvio,
                    PosicionFirma = s.Entidad.PosicionFirma
                },
                SubEntidadId = s.SubEntidadId,
                TipoId = s.TipoId,
                Usuario = s.Usuario,
                IdDependiente = s.IdDependiente,
                Codigo = s.Codigo,
                Identificacion = s.Identificacion,
                Celular = s.Celular,
                Email = s.Email,
                EmailNotificantes = s.EmailNotificantes,
                FechaIngreso = s.FechaIngreso,
                FechaVigencia = s.FechaVigencia,
                IngresoGestorDocumental = s.IngresoGestorDocumental,
                DescripcionIngresoGestorDocumental = s.DescripcionIngresoGestorDocumental,
                SignUuid = s.SignUuid,
                DocId = s.DocId,
                UrlFirma = s.UrlFirma,
                MotivoRechazo = s.MotivoRechazo,
                SolicitudValida = s.SolicitudValida,
                Pagina = s.Pagina,
                FirmarP12 = s.FirmarP12,
                FirmanteFirmarP12 = s.FirmanteFirmarP12
        };
}
