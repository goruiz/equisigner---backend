namespace Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;

public sealed class ConfirmarEnvioFirmaMasivaRespuestaDto
{
    public Guid LoteId { get; init; }
    public EstadoLoteFirmaMasiva Estado { get; init; }
    public int TotalDocumentos { get; init; }
}
