using System.Text.Json.Serialization;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoFilaCarga
{
    Listo,
    SinPdf,
    PdfAmbiguo,
    Duplicado,
    DatosInvalidos
}
