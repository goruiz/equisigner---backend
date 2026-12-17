#nullable enable

using System.Net;
using System.Net.Sockets;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>Se lanza cuando el destino del webhook resuelve a una IP interna no permitida.</summary>
public sealed class DestinoWebhookNoPermitidoException(string mensaje) : Exception(mensaje);

/// <summary>
/// Manejador HTTP del webhook con protección SSRF en el momento de conectar: resuelve el host y solo
/// abre el socket hacia IPs públicas (salvo <see cref="WebhookConfirmacionFirmaOpciones.PermitirHostsInternos"/>).
/// Así se cubren dominios que resuelven a IPs internas y cambios de DNS entre la validación y el envío.
/// No sigue redirecciones ni usa proxy: el webhook sale directo.
/// </summary>
public static class ConexionWebhookSegura
{
    /// <summary>Nombre del cliente registrado en <c>IHttpClientFactory</c>.</summary>
    public const string NombreCliente = "WebhookConfirmacionFirma";

    /// <summary>Crea el manejador primario del cliente del webhook.</summary>
    public static SocketsHttpHandler CrearManejador(WebhookConfirmacionFirmaOpciones opciones) => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectTimeout = opciones.TimeoutEfectivo,
        ConnectCallback = (contexto, cancelacion) => ConectarAsync(contexto.DnsEndPoint, opciones.PermitirHostsInternos, cancelacion),
    };

    /// <summary>Resuelve el host, descarta las IPs internas (si no se permiten) y conecta a la primera que responda.</summary>
    public static async ValueTask<Stream> ConectarAsync(DnsEndPoint destino, bool permitirHostsInternos, CancellationToken cancelacion)
    {
        var direcciones = IPAddress.TryParse(destino.Host, out var ipLiteral)
            ? [ipLiteral]
            : await Dns.GetHostAddressesAsync(destino.Host, cancelacion);

        var permitidas = permitirHostsInternos
            ? direcciones
            : direcciones.Where(ip => !WebhookConfirmacionFirmaValidador.EsIpInterna(ip)).ToArray();

        if (permitidas.Length == 0)
            throw new DestinoWebhookNoPermitidoException(
                $"El host '{destino.Host}' resuelve a una IP interna ({string.Join(", ", direcciones.Select(ip => ip.ToString()))}); no se permite llamar al webhook.");

        Exception? ultimoError = null;
        foreach (var ip in permitidas)
        {
            var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(ip, destino.Port), cancelacion);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException ex)
            {
                socket.Dispose();
                ultimoError = ex;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw ultimoError!;
    }
}
