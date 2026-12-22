using Equisigner.Core.Excepciones;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Infrastructure.Persistence;

/// <summary>
/// Resolución de catálogos por su código estable (ver <c>CodigosCatalogo</c>). Centraliza la búsqueda
/// "código → Guid" que antes cada manejador repetía por su cuenta.
/// </summary>
public static class CatalogosExtensiones
{
    /// <summary>Id del estado con ese código. Lanza <see cref="NotFoundAppException"/> si el catálogo no lo tiene.</summary>
    public static async Task<Guid> ObtenerEstadoIdAsync(this BddEquisignerContext db, string codigo, CancellationToken cancellationToken = default) =>
        await db.Estados.AsNoTracking().Where(e => e.Codigo == codigo).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundAppException($"El estado '{codigo}' no existe en el catálogo de estados.");

    /// <summary>Id del tipo con ese código. Lanza <see cref="NotFoundAppException"/> si el catálogo no lo tiene.</summary>
    public static async Task<Guid> ObtenerTipoIdAsync(this BddEquisignerContext db, string codigo, CancellationToken cancellationToken = default) =>
        await db.Tipos.AsNoTracking().Where(t => t.Codigo == codigo).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundAppException($"El tipo '{codigo}' no existe en el catálogo de tipos.");
}
