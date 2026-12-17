using Azure.Messaging.ServiceBus;

namespace Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;

/// <inheritdoc cref="IColaPreFirmaClient" />
public class ColaPreFirmaClient(ILogger<ColaPreFirmaClient> logger) : IColaPreFirmaClient
{
    public async Task EnviarMensajeAsync(string cadenaConexion, string nombreCola, string mensajeJson, CancellationToken cancellationToken = default)
    {
        var clientOptions = new ServiceBusClientOptions
        {
            TransportType = ServiceBusTransportType.AmqpWebSockets
        };

        try
        {
            await using var client = new ServiceBusClient(cadenaConexion, clientOptions);
            var sender = client.CreateSender(nombreCola);
            await using (sender.ConfigureAwait(false))
            {
                logger.LogInformation(
                    "Cola: iniciando envio. Namespace={Namespace}, Cola={Cola}, TamanoCaracteres={Tamano}",
                    client.FullyQualifiedNamespace, nombreCola, mensajeJson.Length);

                using var lote = await sender.CreateMessageBatchAsync(cancellationToken);
                var mensaje = new ServiceBusMessage(mensajeJson);
                if (!lote.TryAddMessage(mensaje))
                    throw new InvalidOperationException("El mensaje excede el tamano maximo permitido por el lote de Service Bus.");

                await sender.SendMessagesAsync(lote, cancellationToken);

                logger.LogInformation(
                    "Cola: mensaje enviado correctamente. Namespace={Namespace}, Cola={Cola}, MessageId={MessageId}",
                    client.FullyQualifiedNamespace, nombreCola, mensaje.MessageId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cola: fallo el envio. Cola={Cola}", nombreCola);
            throw;
        }
    }
}
