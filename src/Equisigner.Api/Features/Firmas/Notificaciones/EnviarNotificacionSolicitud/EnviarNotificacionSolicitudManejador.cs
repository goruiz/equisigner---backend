using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.Correo;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;

/// <summary>
/// Envia los correos de solicitud, firma, rechazo y notificacion.
/// El firmante y los notificantes reciben mensajes separados con sus respectivas plantillas;
/// solamente el correo de firma exitosa al firmante incluye documentos adjuntos.
/// EjecutarAsync registra los errores sin interrumpir el flujo que origina la notificacion.
/// </summary>
public class EnviarNotificacionSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IServicioCorreo servicioCorreo,
    ILogger<EnviarNotificacionSolicitudManejador> logger) : IEnvioNotificacionSolicitud
{
    /// <summary>Intenta enviar la notificacion sin interrumpir el flujo que la origina.</summary>
    public async Task EjecutarAsync(EnviarNotificacionSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[CORREO-DEBUG] >>> Notificacion solicitud={solicitud.SolicitudId} plantilla={solicitud.IdentificadorPlantilla} email='{solicitud.Email}' notificantes='{solicitud.EmailNotificantes}' archivos={solicitud.Archivos?.Count ?? 0}");
        try
        {
            await EnviarConConfirmacionAsync(solicitud, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar la notificacion por correo de la solicitud {SolicitudId}.", solicitud.SolicitudId);
        }
    }

/// <summary>Envia mensajes separados al firmante y a los notificantes; propaga los errores de configuracion o de SMTP.</summary>
public async Task EnviarConConfirmacionAsync(EnviarNotificacionSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default)
{
    await EnviarCorreoAsync(solicitud, solicitud.Email, solicitud.IdentificadorPlantilla, solicitud.Archivos, cancellationToken);

    if (!string.IsNullOrWhiteSpace(solicitud.EmailNotificantes?.Replace(",", string.Empty)))
    {
        var plantillaNotificantes = solicitud.IdentificadorPlantilla switch
        {
            "PLANTILLACORREOELECTRONICOSOLICITUD" => "PLANTILLACORREOELECTRONICONOTIFICANTES",
            "PLANTILLACORREOELECTRONICOFIRMADO" => "PLANTILLACORREOELECTRONICONOTIFICANTESEXITO",
            _ => throw new InvalidOperationException($"La plantilla '{solicitud.IdentificadorPlantilla}' no tiene una notificacion separada para responsables.")
        };

        await EnviarCorreoAsync(solicitud, solicitud.EmailNotificantes, plantillaNotificantes, null, cancellationToken);
    }
}

private async Task EnviarCorreoAsync(EnviarNotificacionSolicitudSolicitudDto solicitud, string destinatario, string identificadorPlantilla, List<byte[]>? archivos, CancellationToken cancellationToken)
{
    Console.WriteLine($"[CORREO-DEBUG] Buscando plantilla '{identificadorPlantilla}' para destinatario '{destinatario}'...");
    var plantilla = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(identificadorPlantilla, cancellationToken);
    Console.WriteLine($"[CORREO-DEBUG] Plantilla encontrada={plantilla is not null}, HTML={(plantilla?.PlantillaHtml?.Length ?? 0)} chars");

    if (plantilla?.PlantillaHtml is null)
    {
        throw new InvalidOperationException($"No se puede enviar la notificacion de la solicitud {solicitud.SolicitudId}: falta la plantilla '{identificadorPlantilla}'.");
    }

    await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

    var entidad = await dbContext.EntidadesFirma
        .AsNoTracking()
        .FirstOrDefaultAsync(e => e.Id == solicitud.EntidadId, cancellationToken);

    if (entidad is null)
        throw new InvalidOperationException($"No se encontro la entidad {solicitud.EntidadId} para la solicitud {solicitud.SolicitudId}.");

    var cliente = await dbContext.Clientes
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion && !c.EsEliminado, cancellationToken);

    var nombreCompleto = $"{cliente?.Nombres} {cliente?.ApellidoPaterno} {cliente?.ApellidoMaterno}".Trim();
    var nombreNormalizado = nombreCompleto.ToUpperInvariant().Replace("...", string.Empty);

    var (textoContenido, asunto) = identificadorPlantilla switch
    {
        "PLANTILLACORREOELECTRONICOSOLICITUD" => (entidad.TextoContenido, $"SOLICITUD DE FIRMA {nombreNormalizado}"),
        "PLANTILLACORREOELECTRONICOFIRMADO" => (entidad.TextoAceptacion, $"FIRMADO EXITOSAMENTE {nombreNormalizado}"),
        "PLANTILLACORREOELECTRONICORECHAZADO" => (entidad.TextoRechazo, $"RECHAZADO {nombreCompleto}"),
        "PLANTILLACORREOELECTRONICONOTIFICANTES" => (entidad.TextoContenido, $"NOTIFICACIÓN {nombreNormalizado}"),
        "PLANTILLACORREOELECTRONICONOTIFICANTESEXITO" => (entidad.TextoContenido, $"CONFIRMACIÓN DE FIRMA {nombreNormalizado}"),
        _ => throw new InvalidOperationException($"El tipo de correo de la plantilla '{identificadorPlantilla}' no esta soportado.")
    };

    var contenido = (textoContenido ?? string.Empty)
        .Replace("[NOMBRECLIENTE]", nombreNormalizado)
        .Replace("[ENTIDAD]", entidad.Descripcion);

    var cuerpo = plantilla.PlantillaHtml
        .Replace("[NOMBRECLIENTE]", nombreCompleto.ToUpperInvariant().Replace("...", string.Empty))
        .Replace("[ENTIDAD]", entidad.Descripcion)
        .Replace("[DETALLE]", contenido)
        .Replace("[LINK]", solicitud.UrlFirma)
        .Replace("[EMAIL]", destinatario)
        .Replace("[EMAILSOLICITANTE]", destinatario)
        .Replace("[USUARIO]", solicitud.Codigo ?? string.Empty);

    List<AdjuntoCorreo>? adjuntos = null;
    if (identificadorPlantilla == "PLANTILLACORREOELECTRONICOFIRMADO" && archivos is not null)
    {
        adjuntos = archivos
            .Select((archivo, indice) => new AdjuntoCorreo($"{solicitud.Identificacion} - {entidad.Descripcion}{indice + 1}.pdf", archivo))
            .ToList();
    }

    await servicioCorreo.EnviarAsync(new MensajeCorreo(destinatario, asunto, cuerpo, adjuntos), cancellationToken);
}
}
