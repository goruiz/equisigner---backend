using System.Data;

namespace Equisigner.Infrastructure.Persistence;

/// <summary>
/// Fábrica de contextos de base de datos. Centraliza la creación del contexto EF Core del módulo
/// Equisigner (<see cref="BddEquisignerContext"/>) y de conexiones ADO.NET nativas.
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

    /// <summary>
    /// Crea y abre una conexión ADO.NET (<c>Microsoft.Data.SqlClient.SqlConnection</c>) hacia la base de datos
    /// de Equisigner. Usada por el motor ETL. Calificar siempre las tablas con esquema: <c>[Esquema].[Tabla]</c>.
    /// </summary>
    Task<IDbConnection> CrearConexionSqlAsync();
}
