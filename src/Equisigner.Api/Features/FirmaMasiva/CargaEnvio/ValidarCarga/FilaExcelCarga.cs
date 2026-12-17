namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

public sealed class FilaExcelCarga
{
    public int NumeroFila { get; init; }
    public string Identificacion { get; init; } = string.Empty;
    public string Nombres { get; init; } = string.Empty;
    public string Correo { get; init; } = string.Empty;
    public string Celular { get; init; } = string.Empty;
    public string? Archivo { get; init; }
    public string? CorreoCopia { get; init; }
    public string? Codigo { get; init; }
}
