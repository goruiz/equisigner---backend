namespace Equisigner.Features.Firmas.Notificaciones.Correo;

/// <summary>
/// Servidor SMTP para el envío de correos (sección <see cref="Seccion"/>). Valores por defecto para Resend
/// (<c>smtp.resend.com</c>, usuario <c>resend</c>, contraseña = API key). La API key va SIEMPRE en user-secrets o variables de
/// entorno (<c>Smtp__Contrasena</c>), nunca en el repositorio.
/// </summary>
public sealed class CorreoOpciones
{
    public const string Seccion = "Smtp";

    public string Host { get; set; } = string.Empty;

    /// <summary>465 y 2465 usan TLS implícito; el resto (587, 2587, 25...) negocia STARTTLS.</summary>
    public int Puerto { get; set; } = 465;

    public string Usuario { get; set; } = string.Empty;

    /// <summary>Contraseña SMTP; con Resend es la API key.</summary>
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Dirección del remitente. Con Resend debe pertenecer a un dominio verificado (o <c>onboarding@resend.dev</c> en pruebas).</summary>
    public string Remitente { get; set; } = string.Empty;

    /// <summary>Nombre visible del remitente (opcional).</summary>
    public string NombreRemitente { get; set; } = string.Empty;

    public int TimeoutSegundos { get; set; } = 100;

    /// <summary>
    /// Comprueba la revocación (CRL/OCSP) del certificado TLS del servidor. Déjelo en <c>true</c> en producción. Solo en desarrollo,
    /// detrás de proxies/antivirus/redes que bloquean los servidores de revocación, puede ponerse en <c>false</c>
    /// (<c>SslHandshakeException: la función de revocación no puede comprobar la revocación</c>); el certificado se valida igualmente.
    /// </summary>
    public bool ComprobarRevocacionCertificado { get; set; } = true;

    /// <summary>Hay configuración propia lista para usar (servidor y contraseña informados). Si no, se usa la credencial del catálogo.</summary>
    public bool Configurado => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(Contrasena);
}
