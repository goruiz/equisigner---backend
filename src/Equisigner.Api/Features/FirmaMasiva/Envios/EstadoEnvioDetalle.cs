using System.Text.Json.Serialization;

namespace Equisigner.Features.FirmaMasiva.Envios;

/// <summary>
/// Estado del envío a EquiSigner de una fila de un lote. Se persiste como texto.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoEnvioDetalle
{
    Pendiente,
    Enviado,
    Error
}
