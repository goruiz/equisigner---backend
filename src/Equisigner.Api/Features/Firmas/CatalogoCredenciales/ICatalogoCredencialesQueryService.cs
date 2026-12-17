namespace Equisigner.Features.Firmas.CatalogoCredenciales;

/// <summary>
/// Servicio interno de infraestructura para consultar credenciales de integraciones externas
/// (Equisigner Fase 2). No se expone como endpoint HTTP, igual que en el sistema legacy; se
/// inyecta directamente en los Manejadores que requieran resolver una credencial (ej.
/// sincronización con el microservicio Cliente).
/// </summary>
public interface ICatalogoCredencialesQueryService
{
    /// <summary>
    /// Busca la credencial activa (<c>Activo = true</c>, <c>EsEliminado = false</c>) que
    /// corresponde al <paramref name="identificador"/> indicado. Retorna <c>null</c> si no existe.
    /// </summary>
    Task<CatalogoCredencialEntidad?> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default);
}
