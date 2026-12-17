namespace Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;

/// <summary>
/// Cliente de infraestructura para encolar mensajes de pre-firma en Azure Service Bus,
/// equivalente a los bloques ServiceBusClient/ServiceBusSender usados en
/// Modelos/Firma.cs::PreFirmar y PreFirmarMasivos del legacy Equisigner.
/// </summary>
public interface IColaPreFirmaClient
{
    /// <summary>Envia un mensaje JSON a la cola indicada usando la cadena de conexion (Token) y el nombre de cola (Usuario) del catalogo.</summary>
    Task EnviarMensajeAsync(string cadenaConexion, string nombreCola, string mensajeJson, CancellationToken cancellationToken = default);
}
