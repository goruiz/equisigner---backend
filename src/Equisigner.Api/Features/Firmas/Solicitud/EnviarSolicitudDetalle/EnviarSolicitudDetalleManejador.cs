using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;

/// <summary>
/// Equivalente a <c>Modelos/SolicitudDetalle.cs::Enviar</c> (<c>Gestion/Solicitud/Detalle/Enviar</c>).
/// Tras firmar el detalle de un orden, toma el siguiente detalle pendiente (Guardado y SolicitudValida = 0,
/// menor Orden), le actualiza el documento con el recien firmado y envia el correo de solicitud de firma.
/// Si ya no hay detalles pendientes y la solicitud maestra tiene FirmarP12 = 1, estampa el QR final
/// (credencial FIRMARDOCUMENTOQR) y envia el correo de firmado con el documento adjunto.
/// </summary>
public class EnviarSolicitudDetalleManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    EnviarNotificacionSolicitudManejador enviarNotificacionSolicitudManejador,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IHttpClientFactory httpClientFactory,
    IAlmacenDocumentos almacenDocumentos,
    ILogger<EnviarSolicitudDetalleManejador> logger)
{
    private const string IdentificadorFirmarDocumentoQr = "FIRMARDOCUMENTOQR";
    private const string PlantillaFirmado = "PLANTILLACORREOELECTRONICOFIRMADO";

    public async Task<RespuestaEnvelopeDto<EnviarSolicitudDetalleDatosDto>> EjecutarAsync(Guid guidAnterior, Guid guidDocumento, Guid guid, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var estadoGuardadoId = await dbContext.Estados
                .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Guardado)
                .Select(e => e.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var siguiente = await dbContext.SolicitudesDetalle
                .Include(d => d.Solicitud)
                .ThenInclude(s => s!.Entidad)
                .Where(d => d.SolicitudId == guid && d.EstadoId == estadoGuardadoId && d.SolicitudValida == 0)
                .OrderBy(d => d.Orden)
                .FirstOrDefaultAsync(cancellationToken);

            if (siguiente is not null)
            {
                var contenido = await ObtenerDocumentoFirmadoAsync(dbContext, guidDocumento, cancellationToken);

                if (contenido is not null)
                {
                    var documentoDestino = await dbContext.Documentos
                        .FirstOrDefaultAsync(d => d.SolicitudDetalleId == siguiente.Id, cancellationToken);

                    if (documentoDestino is not null)
                    {
                        await documentoDestino.GuardarContenidoAsync(almacenDocumentos, guid, contenido, cancellationToken);
                        await dbContext.SaveChangesAsync(cancellationToken);
                    }
                }

                await enviarNotificacionSolicitudManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
                {
                    SolicitudId = guid,
                    EntidadId = siguiente.Solicitud!.EntidadId,
                    Identificacion = siguiente.Identificacion ?? string.Empty,
                    Email = siguiente.Email ?? string.Empty,
                    EmailNotificantes = siguiente.EmailNotificantes,
                    Codigo = siguiente.Solicitud.Codigo,
                    UrlFirma = siguiente.UrlFirma ?? string.Empty
                }, cancellationToken);

                return new RespuestaEnvelopeDto<EnviarSolicitudDetalleDatosDto>
                {
                    Codigo = 200,
                    Mensaje = "Éxito",
                    Datos = new EnviarSolicitudDetalleDatosDto
                    {
                        Id = siguiente.Id,
                        SolicitudId = siguiente.SolicitudId,
                        Email = siguiente.Email,
                        Orden = siguiente.Orden
                    }
                };
            }

            var maestra = await dbContext.Solicitudes
                .Include(s => s.Entidad)
                .FirstOrDefaultAsync(s => s.Id == guid, cancellationToken);

            if (maestra is not null && maestra.FirmarP12 == 1)
            {
                await NotificarFirmaFinalConQrAsync(dbContext, maestra, guid, cancellationToken);
            }

            return new RespuestaEnvelopeDto<EnviarSolicitudDetalleDatosDto>
            {
                Codigo = 200,
                Mensaje = "No se encontraron solicitudes",
                Datos = null
            };
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error al enviar el siguiente detalle de la solicitud {Guid}", guid);
            return new RespuestaEnvelopeDto<EnviarSolicitudDetalleDatosDto>
            {
                Codigo = 500,
                Mensaje = "Error al Enviar Solicitud Detalle: " + e.Message,
                Datos = null
            };
        }
    }

    private async Task<byte[]?> ObtenerDocumentoFirmadoAsync(BddEquisignerContext dbContext, Guid guidDocumento, CancellationToken cancellationToken)
    {
        var documento = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudDetalleId == guidDocumento)
            .FirstOrDefaultAsync(cancellationToken);

        return documento is null ? null : await documento.LeerContenidoAsync(almacenDocumentos, cancellationToken);
    }

    private async Task NotificarFirmaFinalConQrAsync(BddEquisignerContext dbContext, SolicitudEntidad maestra, Guid guid, CancellationToken cancellationToken)
    {
        var ultimoDocumento = await dbContext.Documentos
            .AsNoTracking()
            .Include(d => d.SolicitudDetalle)
            .Where(d => d.SolicitudDetalle != null && d.SolicitudDetalle.SolicitudId == guid)
            .OrderByDescending(d => d.SolicitudDetalle!.Orden)
            .FirstOrDefaultAsync(cancellationToken);

        if (ultimoDocumento is null)
            return;

        var contenido = await ultimoDocumento.LeerContenidoAsync(almacenDocumentos, cancellationToken);
        if (contenido is null)
            return;

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorFirmarDocumentoQr);
        if (credencial is null)
        {
            logger.LogError("No existe la credencial {Identificador}", IdentificadorFirmarDocumentoQr);
            return;
        }

        var parametros = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["nombre"] = "SOLI-M-0000.pdf",
            ["origen"] = "FirmaPoliza",
            ["arcvhivop12"] = maestra.FirmanteFirmarP12,
            ["pagina"] = maestra.Pagina,
            ["izquierda"] = 520,
            ["derecha"] = 620,
            ["arriba"] = 100,
            ["abajo"] = 2,
            ["base64String"] = Convert.ToBase64String(contenido)
        });

        var httpClient = httpClientFactory.CreateClient();
        using var solicitudHttp = new HttpRequestMessage(HttpMethod.Post, credencial.Url)
        {
            Content = new StringContent(parametros, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrEmpty(credencial.Token))
            solicitudHttp.Headers.TryAddWithoutValidation("Authorization", "Bearer " + credencial.Token);

        using var respuestaHttp = await httpClient.SendAsync(solicitudHttp, cancellationToken);
        var cuerpo = await respuestaHttp.Content.ReadAsStringAsync(cancellationToken);
        respuestaHttp.EnsureSuccessStatusCode();

        using var documentoJson = JsonDocument.Parse(cuerpo);
        var base64 = documentoJson.RootElement.TryGetProperty("data", out var data) ? data.GetString() : null;
        if (string.IsNullOrWhiteSpace(base64))
        {
            logger.LogError("La respuesta del servicio de QR no contiene el documento. Solicitud {Guid}", guid);
            return;
        }

        await enviarNotificacionSolicitudManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
        {
            SolicitudId = maestra.Id,
            EntidadId = maestra.EntidadId,
            Identificacion = maestra.Identificacion,
            Email = maestra.Email,
            Codigo = maestra.Codigo,
            UrlFirma = maestra.UrlFirma ?? string.Empty,
            IdentificadorPlantilla = PlantillaFirmado,
            Archivos = [Convert.FromBase64String(base64)]
        }, cancellationToken);
    }
}
