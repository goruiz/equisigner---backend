namespace Equisigner.Features.FirmaMasiva.Configuracion;

/// <summary>
/// Abstracción de la configuración de Firma Masiva, actualmente respaldada por appsettings.
/// </summary>
public interface IConfiguracionFirmaMasiva
{
    Task<IReadOnlyList<Guid>> ObtenerEntidadesActivasAsync();

    Task<string> ObtenerRutaEntradaAsync(Guid entidadId);

    Task<string> ObtenerCarpetaEntradaAsync(Guid entidadId);

    /// <summary>
    /// Carpeta absoluta donde se copian los PDFs firmados (se crea si no existe), o null si la entidad no tiene
    /// configuración o no guarda firmados en salida. No exige Activo: un lote enviado antes de desactivar la
    /// entidad igual debe copiar sus firmados.
    /// </summary>
    Task<string> ObtenerCarpetaSalidaAsync(Guid entidadId);
}
