using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Infrastructure.Persistence;
using System.Net;
using System.Net.Mail;

namespace Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;

/// <summary>
/// Envia los correos de solicitud, firma, rechazo y notificacion segun los tipos del legacy.
/// El firmante y los notificantes reciben mensajes separados con sus respectivas plantillas;
/// solamente el correo de firma exitosa al firmante incluye documentos adjuntos.
/// EjecutarAsync registra los errores sin interrumpir el flujo que origina la notificacion.
/// </summary>
public class EnviarNotificacionSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    ILogger<EnviarNotificacionSolicitudManejador> logger) : IEnvioNotificacionSolicitud
{
    private const string IdentificadorCredencialEnvioCorreo = "ENVIOCORREOELECTRONICO";

    /// <summary>Intenta enviar la notificacion sin interrumpir el flujo que la origina.</summary>
    public async Task EjecutarAsync(EnviarNotificacionSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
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
    var plantilla = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(identificadorPlantilla, cancellationToken);
    var credencialesCorreo = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialEnvioCorreo, cancellationToken);

    if (plantilla?.PlantillaHtml is null || credencialesCorreo is null)
    {
        throw new InvalidOperationException($"No se puede enviar la notificacion de la solicitud {solicitud.SolicitudId}: falta la plantilla '{identificadorPlantilla}' o la credencial '{IdentificadorCredencialEnvioCorreo}'.");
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

    using var mensaje = new MailMessage
    {
        IsBodyHtml = true,
        SubjectEncoding = System.Text.Encoding.UTF8,
        BodyEncoding = System.Text.Encoding.UTF8,
        Priority = MailPriority.Normal,
        Subject = asunto,
        Body = cuerpo,
        From = new MailAddress(credencialesCorreo.Otp ?? credencialesCorreo.Usuario ?? string.Empty)
    };

    AgregarDestinatarios(mensaje, destinatario);

    if (identificadorPlantilla == "PLANTILLACORREOELECTRONICOFIRMADO" && archivos is not null)
    {
        var contador = 0;
        foreach (var archivo in archivos)
        {
            contador++;
            var nombreArchivo = $"{solicitud.Identificacion} - {entidad.Descripcion}{contador}.pdf";
            mensaje.Attachments.Add(new Attachment(new MemoryStream(archivo), nombreArchivo) { ContentId = nombreArchivo });
        }
    }

    using var clienteSmtp = new SmtpClient(credencialesCorreo.Url)
    {
        Port = int.TryParse(credencialesCorreo.Token, out var puerto) ? puerto : 587,
        EnableSsl = true,
        Timeout = 100000,
        Credentials = new NetworkCredential(credencialesCorreo.Usuario, credencialesCorreo.Contrasena)
    };

    await clienteSmtp.SendMailAsync(mensaje, cancellationToken);
}

    private static void AgregarDestinatarios(MailMessage mensaje, string correos)
    {
        foreach (var correo in correos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            mensaje.To.Add(correo);
        }
    }
}
