namespace Equisigner.Features.FirmaMasiva.Envios.Procesar;

/// <summary>
/// Implementación por defecto de <see cref="IPreparadorPdfFirmaMasiva"/>: envía el PDF tal como está en la carpeta.
/// </summary>
public sealed class PreparadorPdfFirmaMasivaSinCambios : IPreparadorPdfFirmaMasiva
{
    public Task<byte[]> PrepararAsync(Guid entidadId, byte[] pdf, CancellationToken ct) => Task.FromResult(pdf);
}
