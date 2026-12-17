#nullable enable

using System.Net;
using System.Net.Sockets;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Reglas de la configuración del webhook de confirmación de firma. Se aplica desde
/// <c>CrearSolicitudValidador</c> solo cuando la propiedad viene informada.
/// Solo la Url es obligatoria y es lo único que se valida; el resto de campos es opcional y, si
/// viene en el JSON, se guarda y se envía al webhook tal cual.
/// </summary>
public class WebhookConfirmacionFirmaValidador : AbstractValidator<WebhookConfirmacionFirmaDto>
{
    /// <summary>Longitud máxima de la URL (coincide con la columna NVARCHAR(2000)).</summary>
    public const int LongitudMaximaUrl = 2000;

    public WebhookConfirmacionFirmaValidador(IOptions<WebhookConfirmacionFirmaOpciones> opcionesConfiguradas)
    {
        var opciones = opcionesConfiguradas.Value;

        RuleFor(x => x.Url)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("La Url del webhook es obligatoria.")
            .MaximumLength(LongitudMaximaUrl)
            .WithMessage($"La Url del webhook no puede superar {LongitudMaximaUrl} caracteres.")
            .Must(url => IntentarObtenerUri(url, out _))
            .WithMessage("La Url del webhook debe ser una URL absoluta http o https.")
            .Must(url => opciones.PermitirHostsInternos || !EsHostInterno(new Uri(url)))
            .WithMessage("La Url del webhook no puede apuntar a localhost ni a direcciones de red internas.");
    }

    /// <summary>Convierte el texto en una URI absoluta http/https con host.</summary>
    public static bool IntentarObtenerUri(string? url, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var candidata))
            return false;

        if ((candidata.Scheme != Uri.UriSchemeHttp && candidata.Scheme != Uri.UriSchemeHttps) || string.IsNullOrEmpty(candidata.Host))
            return false;

        uri = candidata;
        return true;
    }

    /// <summary>
    /// Indica si la URI apunta a localhost, loopback, redes privadas, enlace local o direcciones no
    /// enrutables. Solo evalúa el host escrito en la URL (no resuelve DNS); al enviar el webhook se
    /// vuelve a comprobar con la IP resuelta.
    /// </summary>
    public static bool EsHostInterno(Uri uri)
    {
        var host = uri.DnsSafeHost.TrimEnd('.');
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            return true;

        return IPAddress.TryParse(host, out var ip) && EsIpInterna(ip);
    }

    /// <summary>Indica si la IP es loopback, privada, de enlace local, no especificada o CGNAT.</summary>
    public static bool EsIpInterna(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
            return true;

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal;

        var b = ip.GetAddressBytes();
        return b[0] == 10                                   // 10.0.0.0/8
            || b[0] == 0                                    // 0.0.0.0/8
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)    // 172.16.0.0/12
            || (b[0] == 192 && b[1] == 168)                 // 192.168.0.0/16
            || (b[0] == 169 && b[1] == 254)                 // 169.254.0.0/16 (enlace local / metadatos de nube)
            || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);  // 100.64.0.0/10 (CGNAT)
    }
}
