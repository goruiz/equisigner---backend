namespace Equisigner.Features.Firmas.Notificaciones.Correo;

/// <summary>Un archivo adjunto de un correo.</summary>
public sealed record AdjuntoCorreo(string Nombre, byte[] Contenido, string TipoContenido = "application/pdf");

/// <summary>Un correo HTML listo para enviar. <see cref="Destinatarios"/> admite varias direcciones separadas por coma.</summary>
public sealed record MensajeCorreo(string Destinatarios, string Asunto, string CuerpoHtml, IReadOnlyList<AdjuntoCorreo>? Adjuntos = null);

/// <summary>Envío de correo por SMTP. Propaga cualquier error de configuración o de red.</summary>
public interface IServicioCorreo
{
    Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default);
}
