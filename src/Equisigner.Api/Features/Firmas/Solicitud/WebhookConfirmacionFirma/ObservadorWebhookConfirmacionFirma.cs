#nullable enable

using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Llama al webhook de confirmación de firma cuando Firmar termina (después de ECLISOFT, LEMFiles y CRM),
/// una sola vez por solicitud. Lee la URL del registro Guardado (<see cref="SolicitudFirmadaEvento.SolicitudOriginalId"/>)
/// y la configuración de la fila "Registro" de <c>Equisigner.WebhookEnvio</c>, donde además guarda cada intento.
/// Los reintentos son solo los del momento de la firma (MaxIntentos seguidos): si todos fallan, marca el último con
/// "No entregado tras N intento(s)" y ya no se vuelve a enviar, aunque se pida firmar de nuevo. Cada intento,
/// exitoso o fallido, queda guardado en la tabla. Sus errores no afectan a la firma (el manejador solo los registra).
/// </summary>
public sealed class ObservadorWebhookConfirmacionFirma(
    IFabricaContextoBaseDatos fabricaContexto,
    IEnviadorWebhookConfirmacionFirma enviador,
    ILogger<ObservadorWebhookConfirmacionFirma> logger)
    : IObservadorSolicitudFirmada
{
    /// <summary>Valor de <c>WebhookEnvio.Origen</c> para los envíos que hace Firmar.</summary>
    public const string OrigenAutomatico = "Automatico";

    private static readonly TimeSpan DesfaseEcuador = TimeSpan.FromHours(-5);

    private static readonly JsonSerializerOptions OpcionesJsonCabeceras = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task SolicitudFirmadaAsync(SolicitudFirmadaEvento evento, CancellationToken cancellationToken)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var guardada = await db.Solicitudes.FirstOrDefaultAsync(s => s.Id == evento.SolicitudOriginalId, cancellationToken);
        if (guardada is null || string.IsNullOrWhiteSpace(guardada.WebhookUrl))
        {
            logger.LogDebug("La Solicitud {SolicitudId} no tiene webhook de confirmación de firma.", evento.SolicitudOriginalId);
            return;
        }

        var intentosPrevios = await db.WebhooksEnvio
            .AsNoTracking()
            .Where(e => e.SolicitudId == guardada.Id
                        && e.Evento == nameof(EventoWebhook.SolicitudFirmada)
                        && e.Intento > WebhookEnvioEntidad.IntentoRegistro)
            .Select(e => new { e.Intento, e.Exitoso })
            .ToListAsync(cancellationToken);

        // Se envía una sola vez por solicitud: los reintentos son solo los del momento de la firma. Si ya hubo
        // intentos (entregado o no), un nuevo pedido de firma no vuelve a enviar.
        if (intentosPrevios.Count > 0)
        {
            logger.LogInformation(
                "El webhook de la Solicitud {SolicitudId} ya se procesó ({Resultado} tras {Intentos} intento(s)); no se vuelve a enviar.",
                guardada.Id, intentosPrevios.Any(e => e.Exitoso) ? "entregado" : "no entregado", intentosPrevios.Max(e => e.Intento));
            return;
        }

        // Mismo id de evento en todos los intentos de este envío, para que el receptor pueda descartar duplicados.
        var idEvento = Guid.NewGuid();

        // La configuración se guardó al crear la Solicitud en la fila "Registro" (Intento 0).
        var configuracionGuardada = await db.WebhooksEnvio
            .AsNoTracking()
            .Where(e => e.SolicitudId == guardada.Id
                        && e.Evento == WebhookEnvioEntidad.EventoRegistro
                        && e.Intento == WebhookEnvioEntidad.IntentoRegistro)
            .OrderByDescending(e => e.FechaIntento)
            .Select(e => e.Configuracion)
            .FirstOrDefaultAsync(cancellationToken);

        WebhookConfirmacionFirmaConfiguracion configuracion;
        try
        {
            configuracion = WebhookConfirmacionFirmaConfiguracion.Deserializar(configuracionGuardada)
                            ?? new WebhookConfirmacionFirmaConfiguracion();
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "La configuración del webhook de la Solicitud {SolicitudId} no es un JSON válido; no se envía.", guardada.Id);
            var fallo = new IntentoEnvioWebhook(1, FechaEcuador.Ahora, 0, null, false,
                $"Configuración ilegible en WebhookEnvio.Configuracion (fila Registro): {ex.Message}", null, new Dictionary<string, string>());
            db.WebhooksEnvio.Add(CrearRegistro(guardada.Id, evento.SolicitudFirmadaId, idEvento, guardada.WebhookUrl, null, fallo));
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        if (!configuracion.NotificaEvento(EventoWebhook.SolicitudFirmada))
        {
            logger.LogInformation("El webhook de la Solicitud {SolicitudId} no está suscrito al evento SolicitudFirmada.", guardada.Id);
            return;
        }

        // Cada intento se guarda apenas termina (no todos al final), para que quede constancia aunque el
        // proceso se caiga a mitad de los reintentos.
        var registros = new List<WebhookEnvioEntidad>();
        string? cuerpo = null;
        ResultadoEnvioWebhook resultado;
        try
        {
            cuerpo = (await ArmarPayloadAsync(db, guardada, evento, idEvento, configuracion, cancellationToken)).Serializar();
            resultado = await enviador.EnviarAsync(
                new EnvioWebhook(guardada.WebhookUrl, configuracion, idEvento, EventoWebhook.SolicitudFirmada, cuerpo),
                cancellationToken,
                async intento =>
                {
                    var registro = CrearRegistro(guardada.Id, evento.SolicitudFirmadaId, idEvento, guardada.WebhookUrl, cuerpo, intento);
                    registros.Add(registro);
                    db.WebhooksEnvio.Add(registro);
                    await GuardarIntentoAsync(db, guardada.Id, registro.Intento, cancellationToken);
                });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Error no previsto (al armar el payload, al guardar, etc.): se deja una fila con el motivo para que
            // el fallo se vea en la tabla y no solo en el log. La excepción sigue hacia Firmar, que la registra.
            var fallo = new IntentoEnvioWebhook(registros.Count + 1, FechaEcuador.Ahora, 0, null, false,
                $"Error inesperado al enviar el webhook: {ex.Message}", null, new Dictionary<string, string>());
            var registroFallo = CrearRegistro(guardada.Id, evento.SolicitudFirmadaId, idEvento, guardada.WebhookUrl, cuerpo, fallo);
            MarcarNoEntregado(registroFallo);
            db.WebhooksEnvio.Add(registroFallo);
            try
            {
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception exGuardar)
            {
                logger.LogError(exGuardar, "No se pudo registrar en Equisigner.WebhookEnvio el fallo del webhook de la Solicitud {SolicitudId} (IdEvento {IdEvento}).",
                    guardada.Id, idEvento);
            }
            throw;
        }

        if (!resultado.Exitoso && registros.Count > 0)
        {
            // Deja constancia en la última fila de que el envío se dio por perdido.
            var ultimo = registros[^1];
            MarcarNoEntregado(ultimo);
            logger.LogWarning("No se pudo entregar el webhook de la Solicitud {SolicitudId} tras {Intentos} intento(s); ver Equisigner.WebhookEnvio (IdEvento {IdEvento}).",
                guardada.Id, ultimo.Intento, idEvento);
        }

        // Guarda la marca "No entregado" y, si algún intento no se pudo guardar en su momento, lo guarda ahora.
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Guarda el intento recién terminado. Si la BD falla, no corta los reintentos: la fila queda pendiente en
    /// el contexto y se vuelve a intentar guardar al final del envío.
    /// </summary>
    private async Task GuardarIntentoAsync(
        Equisigner.Infrastructure.Persistence.BddEquisignerContext db, Guid solicitudId, int intento, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "No se pudo guardar el intento {Intento} del webhook de la Solicitud {SolicitudId}; se reintentará al final del envío.",
                intento, solicitudId);
        }
    }

    /// <summary>Agrega al error de la fila la marca de que el envío se dio por perdido.</summary>
    private static void MarcarNoEntregado(WebhookEnvioEntidad registro) =>
        registro.Error = Recortar(
            $"{registro.Error} | {MarcaNoEntregado(registro.Intento)}".TrimStart(' ', '|'),
            WebhookEnvioEntidad.LongitudMaximaError);

    /// <summary>Texto que se agrega al error del último intento fallido.</summary>
    internal static string MarcaNoEntregado(int intentos) =>
        $"No entregado tras {intentos} intento(s); no se reintenta más.";

    private static async Task<PayloadWebhookConfirmacionFirma> ArmarPayloadAsync(
        Equisigner.Infrastructure.Persistence.BddEquisignerContext db,
        SolicitudEntidad guardada,
        SolicitudFirmadaEvento evento,
        Guid idEvento,
        WebhookConfirmacionFirmaConfiguracion configuracion,
        CancellationToken cancellationToken)
    {
        var fechaFirma = await db.Solicitudes
            .AsNoTracking()
            .Where(s => s.Id == evento.SolicitudFirmadaId)
            .Select(s => (DateTime?)s.FechaIngreso)
            .FirstOrDefaultAsync(cancellationToken);

        var entidad = await db.EntidadesFirma
            .AsNoTracking()
            .Where(e => e.Id == guardada.EntidadId)
            .Select(e => e.IdLegacy)
            .FirstOrDefaultAsync(cancellationToken);

        var documentos = await db.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == evento.SolicitudFirmadaId)
            .OrderBy(d => d.FechaCreacion)
            .Select(d => new DocumentoPayloadWebhook(d.Id, d.Nombre + d.Extension))
            .ToListAsync(cancellationToken);

        return new PayloadWebhookConfirmacionFirma(
            idEvento,
            TiposEventoWebhook.SolicitudFirmada,
            AHoraEcuador(FechaEcuador.Ahora),
            configuracion.ReferenciaExterna,
            new SolicitudPayloadWebhook(
                guardada.Id,
                guardada.Codigo,
                entidad?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                guardada.Identificacion,
                guardada.Email,
                TiposEventoWebhook.EstadoFirmado,
                AHoraEcuador(fechaFirma ?? FechaEcuador.Ahora),
                documentos));
    }

    private static WebhookEnvioEntidad CrearRegistro(
        Guid solicitudId, Guid solicitudFirmadaId, Guid idEvento, string url, string? cuerpo, IntentoEnvioWebhook intento) => new()
    {
        Id = Guid.NewGuid(),
        SolicitudId = solicitudId,
        SolicitudFirmadaId = solicitudFirmadaId,
        IdEvento = idEvento,
        Evento = nameof(EventoWebhook.SolicitudFirmada),
        Intento = intento.Intento,
        Url = Recortar(url, 2000)!,
        CabecerasEnviadas = intento.CabecerasEnviadas.Count == 0 ? null : JsonSerializer.Serialize(intento.CabecerasEnviadas, OpcionesJsonCabeceras),
        CuerpoEnviado = cuerpo,
        FechaIntento = intento.FechaIntento,
        DuracionMs = intento.DuracionMs,
        CodigoHttp = intento.CodigoHttp,
        Exitoso = intento.Exitoso,
        Error = Recortar(intento.Error, WebhookEnvioEntidad.LongitudMaximaError),
        RespuestaCuerpo = Recortar(intento.RespuestaCuerpo, WebhookEnvioEntidad.LongitudMaximaRespuesta),
        Origen = OrigenAutomatico,
    };

    private static DateTimeOffset AHoraEcuador(DateTime fecha) =>
        new(DateTime.SpecifyKind(fecha, DateTimeKind.Unspecified), DesfaseEcuador);

    private static string? Recortar(string? texto, int maximo) =>
        texto is null || texto.Length <= maximo ? texto : texto[..maximo];
}
