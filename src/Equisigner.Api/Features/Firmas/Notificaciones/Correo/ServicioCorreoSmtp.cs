using Equisigner.Features.Firmas.CatalogoCredenciales;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Equisigner.Features.Firmas.Notificaciones.Correo;

/// <summary>
/// Envía correos con MailKit (soporta TLS implícito en 465 y STARTTLS en 587/2587/25). Toma la configuración de la sección
/// <c>Smtp</c> y, si no está completa, de la credencial <c>ENVIOCORREOELECTRONICO</c> del catálogo (Url = host, Token = puerto,
/// Usuario/Contrasena, Otp = remitente), que es como operan los entornos existentes.
/// </summary>
public sealed class ServicioCorreoSmtp(
    IOptions<CorreoOpciones> opciones,
    ICatalogoCredencialesQueryService catalogoCredenciales,
    ILogger<ServicioCorreoSmtp> logger) : IServicioCorreo
{
    private const string IdentificadorCredencialEnvioCorreo = "ENVIOCORREOELECTRONICO";

    public async Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("[CORREO-DEBUG] ===== INICIO ENVIO DE CORREO =====");
        try
        {
            Console.WriteLine("[CORREO-DEBUG] 1/6 Resolviendo configuracion SMTP...");
            var configuracion = await ResolverConfiguracionAsync(cancellationToken);
            Console.WriteLine($"[CORREO-DEBUG]     Origen: {(opciones.Value.Configurado ? "seccion Smtp (appsettings/secrets)" : "catalogo ENVIOCORREOELECTRONICO")}");
            Console.WriteLine($"[CORREO-DEBUG]     Host={configuracion.Host} Puerto={configuracion.Puerto} Seguridad={OpcionesSeguridad(configuracion.Puerto)} Timeout={configuracion.TimeoutSegundos}s");
            Console.WriteLine($"[CORREO-DEBUG]     Usuario='{configuracion.Usuario}' Contrasena: longitud={configuracion.Contrasena?.Length ?? 0}, empieza con 're_'={configuracion.Contrasena?.StartsWith("re_") == true}, espacios al borde={configuracion.Contrasena != configuracion.Contrasena?.Trim()}");
            Console.WriteLine($"[CORREO-DEBUG]     Remitente='{configuracion.Remitente}' NombreRemitente='{configuracion.NombreRemitente}'");

            Console.WriteLine($"[CORREO-DEBUG] 2/6 Construyendo mensaje. Destinatarios='{mensaje.Destinatarios}' Asunto='{mensaje.Asunto}' CuerpoHtml={mensaje.CuerpoHtml?.Length ?? 0} chars Adjuntos={mensaje.Adjuntos?.Count ?? 0}");
            using var mime = ConstruirMensaje(mensaje, configuracion);
            Console.WriteLine($"[CORREO-DEBUG]     From={mime.From} To={mime.To}");

            using var cliente = new SmtpClient
            {
                Timeout = configuracion.TimeoutSegundos * 1000,
                CheckCertificateRevocation = opciones.Value.ComprobarRevocacionCertificado,
            };
            Console.WriteLine($"[CORREO-DEBUG] 3/6 Conectando a {configuracion.Host}:{configuracion.Puerto}...");
            await cliente.ConnectAsync(configuracion.Host, configuracion.Puerto, OpcionesSeguridad(configuracion.Puerto), cancellationToken);
            Console.WriteLine($"[CORREO-DEBUG]     Conectado. Seguro={cliente.IsSecure} Capacidades={cliente.Capabilities}");

            if (!string.IsNullOrWhiteSpace(configuracion.Contrasena))
            {
                Console.WriteLine($"[CORREO-DEBUG] 4/6 Autenticando como '{configuracion.Usuario}'...");
                await cliente.AuthenticateAsync(configuracion.Usuario, configuracion.Contrasena, cancellationToken);
                Console.WriteLine($"[CORREO-DEBUG]     Autenticado={cliente.IsAuthenticated}");
            }
            else
            {
                Console.WriteLine("[CORREO-DEBUG] 4/6 SIN contrasena: se omite la autenticacion.");
            }

            Console.WriteLine("[CORREO-DEBUG] 5/6 Enviando mensaje...");
            var respuesta = await cliente.SendAsync(mime, cancellationToken);
            Console.WriteLine($"[CORREO-DEBUG]     Respuesta del servidor: {respuesta}");

            Console.WriteLine("[CORREO-DEBUG] 6/6 Desconectando...");
            await cliente.DisconnectAsync(true, cancellationToken);

            logger.LogInformation("Correo enviado por {Host}:{Puerto} ({Adjuntos} adjuntos).", configuracion.Host, configuracion.Puerto, mensaje.Adjuntos?.Count ?? 0);
            Console.WriteLine("[CORREO-DEBUG] ===== CORREO ENVIADO OK =====");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CORREO-DEBUG] !!!! FALLO: {ex.GetType().FullName}: {ex.Message}");
            if (ex is SmtpCommandException cmd)
                Console.WriteLine($"[CORREO-DEBUG]     SmtpCommandException StatusCode={cmd.StatusCode} ErrorCode={cmd.ErrorCode} Mailbox={cmd.Mailbox}");
            if (ex is AuthenticationException)
                Console.WriteLine("[CORREO-DEBUG]     Fallo de AUTENTICACION: revise la API key (Smtp:Contrasena) y el Usuario ('resend').");
            for (var inner = ex.InnerException; inner is not null; inner = inner.InnerException)
                Console.WriteLine($"[CORREO-DEBUG]     Interna: {inner.GetType().FullName}: {inner.Message}");
            Console.WriteLine($"[CORREO-DEBUG]     StackTrace: {ex.StackTrace}");
            throw;
        }
    }

    /// <summary>465/2465: TLS desde el inicio de la conexión; resto: STARTTLS obligatorio (nunca se envía en claro).</summary>
    internal static SecureSocketOptions OpcionesSeguridad(int puerto) =>
        puerto is 465 or 2465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

    internal static MimeMessage ConstruirMensaje(MensajeCorreo mensaje, ConfiguracionSmtp configuracion)
    {
        if (string.IsNullOrWhiteSpace(configuracion.Remitente))
            throw new InvalidOperationException("Falta el remitente del correo: configure Smtp:Remitente (con Resend, una dirección de un dominio verificado).");

        var mime = new MimeMessage();
        mime.From.Add(string.IsNullOrWhiteSpace(configuracion.NombreRemitente)
            ? MailboxAddress.Parse(configuracion.Remitente)
            : new MailboxAddress(configuracion.NombreRemitente, configuracion.Remitente));

        var destinatarios = mensaje.Destinatarios.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (destinatarios.Length == 0)
            throw new InvalidOperationException("El correo no tiene destinatarios.");
        foreach (var destinatario in destinatarios)
            mime.To.Add(MailboxAddress.Parse(destinatario));

        mime.Subject = mensaje.Asunto;
        var cuerpo = new BodyBuilder { HtmlBody = mensaje.CuerpoHtml };
        foreach (var adjunto in mensaje.Adjuntos ?? [])
            cuerpo.Attachments.Add(adjunto.Nombre, adjunto.Contenido, ContentType.Parse(adjunto.TipoContenido));
        mime.Body = cuerpo.ToMessageBody();
        return mime;
    }

    private async Task<ConfiguracionSmtp> ResolverConfiguracionAsync(CancellationToken cancellationToken)
    {
        var propia = opciones.Value;
        if (propia.Configurado)
            return new ConfiguracionSmtp(propia.Host.Trim(), propia.Puerto, propia.Usuario, propia.Contrasena, propia.Remitente.Trim(), propia.NombreRemitente.Trim(), propia.TimeoutSegundos);

        var credencial = await catalogoCredenciales.BuscarPorIdentificadorAsync(IdentificadorCredencialEnvioCorreo, cancellationToken);
        if (credencial is null || string.IsNullOrWhiteSpace(credencial.Url))
            throw new InvalidOperationException(
                "No hay servidor de correo configurado: defina Smtp:Host y Smtp:Contrasena (API key) o cree la credencial 'ENVIOCORREOELECTRONICO' en el catálogo.");

        var remitente = !string.IsNullOrWhiteSpace(propia.Remitente) ? propia.Remitente : credencial.Otp ?? credencial.Usuario ?? string.Empty;
        return new ConfiguracionSmtp(credencial.Url.Trim(), int.TryParse(credencial.Token, out var puerto) ? puerto : 587,
            credencial.Usuario ?? string.Empty, credencial.Contrasena ?? string.Empty, remitente.Trim(), propia.NombreRemitente.Trim(), propia.TimeoutSegundos);
    }

    internal sealed record ConfiguracionSmtp(string Host, int Puerto, string Usuario, string Contrasena, string Remitente, string NombreRemitente, int TimeoutSegundos);
}
