using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Equisigner.Infrastructure.Persistence;

/// <summary>
/// Fábrica de tiempo de diseño usada por las herramientas de EF Core (<c>dotnet ef migrations add</c>,
/// <c>dotnet ef database update</c>). Resuelve la cadena de conexión <c>ConnectionStrings:WebApiDatabase</c> desde
/// appsettings, user-secrets o variables de entorno, o bien de la variable <c>EQUISIGNER_DESIGN_CONNECTION</c>.
/// Para generar migraciones no hace falta que la base exista: sólo se usa el modelo.
/// </summary>
public class BddEquisignerContextFactory : IDesignTimeDbContextFactory<BddEquisignerContext>
{
    private const string CadenaDisenoPorDefecto =
        "Server=(localdb)\\MSSQLLocalDB;Database=EquisignerDiseno;Trusted_Connection=True;TrustServerCertificate=True";

    public BddEquisignerContext CreateDbContext(string[] args)
    {
        var ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var configuracion = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{ambiente}.json", optional: true)
            .AddUserSecrets<BddEquisignerContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var cadena = Environment.GetEnvironmentVariable("EQUISIGNER_DESIGN_CONNECTION")
            ?? configuracion.GetConnectionString(FabricaContextoBaseDatos.NombreCadenaConexion);

        if (string.IsNullOrWhiteSpace(cadena) || cadena.Contains("CAMBIAR", StringComparison.OrdinalIgnoreCase))
            cadena = CadenaDisenoPorDefecto;

        var opciones = new DbContextOptionsBuilder<BddEquisignerContext>()
            .UseSqlServer(cadena, FabricaContextoBaseDatos.ConfigurarSqlServer)
            .Options;

        return new BddEquisignerContext(opciones);
    }
}
