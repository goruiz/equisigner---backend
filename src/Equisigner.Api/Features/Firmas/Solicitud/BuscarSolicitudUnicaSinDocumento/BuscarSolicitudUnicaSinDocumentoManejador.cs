using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

/// <summary>
/// Equivalente al legacy <c>Solicitud.BuscarIdUnicoSinDocumento(Guid)</c>: busca por
/// <c>IdDependiente</c> la solicitud con mayor vigencia, sin documentos, y responde con el sobre
/// legacy (siempre HTTP 200, codigo 500 cuando no hay resultado o ocurre un error).
/// </summary>
public class BuscarSolicitudUnicaSinDocumentoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<RespuestaEnvelopeDto<BuscarSolicitudUnicaSinDocumentoDatosDto>> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var s = await dbContext.Solicitudes
                .AsNoTracking()
                .Include(x => x.Estado)
                .Include(x => x.Entidad)
                .Where(x => x.IdDependiente == guid)
                .OrderByDescending(x => x.FechaVigencia)
                .FirstOrDefaultAsync(cancellationToken);

            if (s is null)
            {
                return new RespuestaEnvelopeDto<BuscarSolicitudUnicaSinDocumentoDatosDto>
                {
                    Codigo = 500,
                    Mensaje = "No se encontraron datos con el código de solicitud",
                    Datos = null
                };
            }

            return new RespuestaEnvelopeDto<BuscarSolicitudUnicaSinDocumentoDatosDto>
            {
                Codigo = 200,
                Mensaje = "Éxito",
                Datos = new BuscarSolicitudUnicaSinDocumentoDatosDto
                {
                    SolicitudId = s.Id,
                    Solicitud = new BuscarSolicitudUnicaSinDocumentoSolicitudDto
                    {
                        Id = s.Id,
                        EstadoId = s.Estado?.IdLegacy ?? 0,
                        Estado = s.Estado is null ? null : new BuscarSolicitudUnicaSinDocumentoEstadoDto
                        {
                            Id = s.Estado.IdLegacy ?? 0,
                            Descipcion = s.Estado.Descripcion
                        },
                        EntidadId = s.Entidad?.IdLegacy ?? 0,
                        Entidad = s.Entidad is null ? null : new BuscarSolicitudUnicaSinDocumentoEntidadDto
                        {
                            Id = s.Entidad.IdLegacy ?? 0,
                            Descipcion = s.Entidad.Descripcion,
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
                            TramaSubidaGestorDocumental = s.Entidad.TramaSubidaGestorDocumental,
                            TramaDescargaGestorDocumental = s.Entidad.TramaDescargaGestorDocumental,
                            TipoDocumentoEnvio = s.Entidad.TipoDocumentoEnvio,
                            PosicionFirma = s.Entidad.PosicionFirma
                        },
                        Codigo = s.Codigo,
                        Identificacion = s.Identificacion,
                        Celular = s.Celular,
                        Email = s.Email,
                        FechaIngreso = s.FechaIngreso,
                        FechaVigencia = s.FechaVigencia,
                        IngresoGestorDocumental = s.IngresoGestorDocumental,
                        SignUuid = s.SignUuid,
                        DocId = s.DocId,
                        UrlFirma = s.UrlFirma,
                        MotivoRechazo = s.MotivoRechazo,
                        SolicitudValida = s.SolicitudValida
                    }
                }
            };
        }
        catch (Exception e)
        {
            return new RespuestaEnvelopeDto<BuscarSolicitudUnicaSinDocumentoDatosDto>
            {
                Codigo = 500,
                Mensaje = "Error Consultar Solicitud: " + e.Message,
                Datos = null
            };
        }
    }
}
