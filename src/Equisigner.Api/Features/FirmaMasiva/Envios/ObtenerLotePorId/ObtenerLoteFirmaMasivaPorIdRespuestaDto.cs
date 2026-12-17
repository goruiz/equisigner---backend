namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotePorId;

public sealed class ObtenerLoteFirmaMasivaPorIdRespuestaDto
{
    public Guid Id { get; init; }
    public Guid EntidadId { get; init; }
    public string? EntidadDescripcion { get; init; }
    public string Descripcion { get; init; } = string.Empty;
    public EstadoLoteFirmaMasiva Estado { get; init; }
    public int TotalDocumentos { get; init; }
    public int Enviados { get; init; }
    public int Errores { get; init; }
    public string? UsuarioEmail { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime? FechaInicioProceso { get; init; }
    public DateTime? FechaFinProceso { get; init; }

    // Conteos de estado de firma: se calculan al leer, después de la consulta del lote.
    public int Firmados { get; set; }
    public int Rechazados { get; set; }
    public int Vencidos { get; set; }
    public int PendientesFirma { get; set; }
    public int OtrosEstadosFirma { get; set; }

    /// <summary>
    /// Filas cuyo PDF firmado ya se copió a la carpeta de salida.
    /// </summary>
    public int CopiadosSalida { get; init; }

    public IReadOnlyList<LoteFirmaMasivaDetalleRespuestaDto> Detalles { get; init; } = [];
}

public sealed class LoteFirmaMasivaDetalleRespuestaDto
{
    public int FilaExcel { get; init; }
    public string Identificacion { get; init; } = string.Empty;
    public string Nombres { get; init; } = string.Empty;
    public string Correo { get; init; } = string.Empty;
    public string Celular { get; init; } = string.Empty;
    public string ArchivoPdf { get; init; } = string.Empty;
    public EstadoEnvioDetalle Estado { get; init; }
    public Guid? SolicitudId { get; init; }
    public string? Error { get; init; }
    public DateTime? FechaEnvio { get; init; }
    public bool CopiadoSalida { get; init; }
    public DateTime? FechaCopiadoSalida { get; init; }

    // Estado de firma en EquiSigner: se calcula al leer, después de la consulta del lote.
    public EstadoFirmaDetalle EstadoFirma { get; set; }
    public string DescripcionEstadoFirma { get; set; }
    public DateTime? FechaEstadoFirma { get; set; }
    public string MotivoRechazo { get; set; }
    public DateTime? FechaVigencia { get; set; }
}
