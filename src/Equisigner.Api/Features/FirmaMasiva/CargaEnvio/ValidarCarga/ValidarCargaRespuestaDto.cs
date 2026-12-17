namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Resultado de validar una carga de Firma Masiva contra los PDFs disponibles.
/// </summary>
public sealed class ValidarCargaRespuestaDto
{
    public Guid EntidadId { get; init; }
    public string RutaEntrada { get; init; } = string.Empty;
    public int TotalFilas { get; init; }
    public int Listos { get; init; }
    public int ConObservaciones { get; init; }
    public IReadOnlyList<string> PdfSinFila { get; init; } = [];
    public IReadOnlyList<FilaCargaRespuestaDto> Filas { get; init; } = [];
}

public sealed class FilaCargaRespuestaDto
{
    public int Fila { get; init; }
    public string? Identificacion { get; init; }
    public string? Nombres { get; init; }
    public string? Correo { get; init; }
    public string? Celular { get; init; }
    public string? CorreoCopia { get; init; }
    public string? Codigo { get; init; }
    public string? ArchivoPdf { get; init; }
    public EstadoFilaCarga Estado { get; init; }
    public IReadOnlyList<string> Observaciones { get; init; } = [];
}
