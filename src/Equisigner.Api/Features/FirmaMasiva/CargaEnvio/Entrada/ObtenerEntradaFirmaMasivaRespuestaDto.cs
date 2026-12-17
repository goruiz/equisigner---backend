namespace Equisigner.Features.FirmaMasiva.CargaEnvio.Entrada;

/// <summary>
/// Resumen de la carpeta de entrada de una entidad de Firma Masiva.
/// </summary>
public sealed class ObtenerEntradaFirmaMasivaRespuestaDto
{
    public string RutaEntrada { get; init; } = string.Empty;

    public int CantidadPdf { get; init; }

    public DateTime? FechaModificacion { get; init; }
}
