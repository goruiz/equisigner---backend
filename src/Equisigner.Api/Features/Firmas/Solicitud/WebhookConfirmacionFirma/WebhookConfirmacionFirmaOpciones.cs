namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Configuración del webhook de confirmación de firma (sección <see cref="Seccion"/> del appsettings).
/// La política de envío (timeout y reintentos) la controla el servidor, no el cliente que crea la solicitud.
/// </summary>
public sealed class WebhookConfirmacionFirmaOpciones
{
    /// <summary>Nombre de la sección en appsettings.</summary>
    public const string Seccion = "WEBHOOK_CONFIRMACION_FIRMA";

    /// <summary>
    /// Permite URLs de webhook hacia localhost, IPs privadas o de enlace local. Debe quedar en
    /// <c>false</c> en QA y producción para evitar que un cliente haga que el servidor llame a
    /// servicios internos (SSRF); se activa en local/dev para probar con un receptor local.
    /// Se aplica al validar la URL y, al enviar, a la IP real a la que se conecta.
    /// </summary>
    public bool PermitirHostsInternos { get; set; }

    /// <summary>Intentos totales por envío (1 a 5). Por defecto 3.</summary>
    public int MaxIntentos { get; set; } = 3;

    /// <summary>Tiempo máximo de cada intento en segundos (1 a 30). Por defecto 10.</summary>
    public int TimeoutSegundos { get; set; } = 10;

    /// <summary>
    /// Espera base entre intentos en milisegundos; se duplica en cada reintento (1 s, 2 s…).
    /// Por defecto 1000. Máximo 10000.
    /// </summary>
    public int EsperaBaseMilisegundos { get; set; } = 1000;

    /// <summary><see cref="MaxIntentos"/> acotado a 1–5.</summary>
    public int MaxIntentosEfectivo => Math.Clamp(MaxIntentos, 1, 5);

    /// <summary><see cref="TimeoutSegundos"/> acotado a 1–30.</summary>
    public TimeSpan TimeoutEfectivo => TimeSpan.FromSeconds(Math.Clamp(TimeoutSegundos, 1, 30));

    /// <summary>Espera antes del intento siguiente al número <paramref name="intento"/> (1 s, 2 s, 4 s…).</summary>
    public TimeSpan EsperaTrasIntento(int intento) =>
        TimeSpan.FromMilliseconds(Math.Clamp(EsperaBaseMilisegundos, 0, 10000) * Math.Pow(2, Math.Max(0, intento - 1)));
}
