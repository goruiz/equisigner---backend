namespace Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;

/// <summary>
/// Datos del formulario (multipart/form-data) para confirmar el envío de una carga validada.
/// </summary>
public sealed class ConfirmarEnvioFirmaMasivaSolicitudDto
{
    public Guid EntidadId { get; set; }
    public string? Descripcion { get; set; }
    public Guid ClaveIdempotencia { get; set; }

    /// <summary>
    /// Cantidad de filas Listo que el usuario vio en el paso ③.
    /// </summary>
    public int ListosEsperados { get; set; }

    public IFormFile? Archivo { get; set; }
}
