namespace Equisigner.Features.FirmaMasiva.Envios.Procesar;

/// <summary>
/// Punto de extensión para transformar el PDF de una fila antes de crear la solicitud en EquiSigner.
/// Hoy no se modifica el documento (<see cref="PreparadorPdfFirmaMasivaSinCambios"/>). Más adelante aquí irán
/// el aplanado del PDF y las firmas institucionales con QR (servicio <c>FIRMARDOCUMENTOQR</c>), según lo que
/// confirme el equipo, sin tener que tocar el trabajo de procesamiento.
/// </summary>
public interface IPreparadorPdfFirmaMasiva
{
    /// <summary>
    /// Devuelve el PDF que se enviará a EquiSigner para la entidad indicada.
    /// </summary>
    Task<byte[]> PrepararAsync(Guid entidadId, byte[] pdf, CancellationToken ct);
}
