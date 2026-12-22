namespace Equisigner.Infrastructure.Persistence;

/// <summary>
/// Fábrica de contextos de base de datos. Centraliza la creación del contexto EF Core del módulo
/// Equisigner (<see cref="BddEquisignerContext"/>).
/// Los manejadores la usan en lugar de inyectar el <c>DbContext</c> directamente para poder
/// crear contextos de vida corta (también desde trabajos en segundo plano) y sustituirla en pruebas.
/// </summary>
public interface IFabricaContextoBaseDatos
{
    /// <summary>
    /// Crea un contexto de EF Core hacia el esquema <c>Equisigner</c>. El llamador es responsable
    /// de liberarlo (<c>await using</c>).
    /// </summary>
    Task<BddEquisignerContext> CrearDbContextEquisignerAsync();
}
