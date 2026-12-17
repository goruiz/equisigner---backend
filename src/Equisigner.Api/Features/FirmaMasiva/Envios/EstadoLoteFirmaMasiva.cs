using System.Text.Json.Serialization;

namespace Equisigner.Features.FirmaMasiva.Envios;

/// <summary>
/// Estado de procesamiento de un lote de Firma Masiva. Se persiste como texto.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoLoteFirmaMasiva
{
    EnCola,
    Procesando,
    Terminado,
    TerminadoConErrores
}
