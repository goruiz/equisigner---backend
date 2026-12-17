namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;

/// <summary>
/// Misma forma que <c>DataPaginated</c> de los demás listados (<c>totalRecords</c>, <c>data</c>), pero tipada.
/// </summary>
public sealed class ObtenerLotesFirmaMasivaPaginadoRespuestaDto
{
    public int TotalRecords { get; init; }
    public IReadOnlyList<LoteFirmaMasivaResumenDto> Data { get; init; } = [];
}

public sealed class LoteFirmaMasivaResumenDto
{
    public Guid Id { get; init; }
    public Guid EntidadId { get; init; }
    public string? EntidadDescripcion { get; init; }
    public string Descripcion { get; init; } = string.Empty;
    public string NombreArchivoExcel { get; init; } = string.Empty;
    public EstadoLoteFirmaMasiva Estado { get; init; }
    public bool EnProceso { get; init; }
    public int TotalDocumentos { get; init; }
    public int Enviados { get; init; }
    public int Errores { get; init; }
    public string? UsuarioEmail { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime? FechaInicioProceso { get; init; }
    public DateTime? FechaFinProceso { get; init; }

    // Conteos de estado de firma: se calculan al leer, solo para los lotes de la página.
    public int Firmados { get; set; }
    public int Rechazados { get; set; }
    public int Vencidos { get; set; }
    public int PendientesFirma { get; set; }
    public int OtrosEstadosFirma { get; set; }
}
