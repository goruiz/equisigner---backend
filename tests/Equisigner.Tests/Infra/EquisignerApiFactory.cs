using Equisigner.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Equisigner.Tests.Infra;

/// <summary>
/// Servidor completo de la API para pruebas de integración: usa el pipeline real (Program), pero sustituye la base de datos
/// SQL Server por EF Core InMemory y apunta las carpetas a un directorio temporal. No requiere servicios externos.
/// </summary>
public sealed class EquisignerApiFactory : WebApplicationFactory<Program>
{
    private readonly string nombreBase = Guid.NewGuid().ToString();
    private readonly string directorioTemporal = Path.Combine(Path.GetTempPath(), "equisigner-tests-" + Guid.NewGuid().ToString("N"));

    /// <summary>Fábrica de contextos InMemory compartida por la API y por la propia prueba para preparar datos.</summary>
    public IFabricaContextoBaseDatos Fabrica => new FabricaInMemory(nombreBase);

    /// <summary>Almacén de documentos real de la API (apunta al directorio temporal de la prueba).</summary>
    public Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos Almacen =>
        Services.GetRequiredService<Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuracion) =>
            configuracion.AddInMemoryCollection(new Dictionary<string, string>
            {
                ["AlmacenDocumentos:RutaRaiz"] = Path.Combine(directorioTemporal, "documentos"),
                ["FIRMA_MASIVA:Raiz"] = Path.Combine(directorioTemporal, "firma-masiva"),
                ["FIRMA_MASIVA:Raiz_linux"] = Path.Combine(directorioTemporal, "firma-masiva"),
                ["Hangfire:Almacenamiento"] = "InMemory",
                ["Desarrollo:AplicarMigraciones"] = "false",
                ["Desarrollo:Sembrar"] = "false",
                ["Desarrollo:FirmaLocal:Habilitado"] = "false",
                ["Gotenberg:Url"] = "http://localhost:3000"
            }));

        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IFabricaContextoBaseDatos>();
            servicios.AddSingleton<IFabricaContextoBaseDatos>(_ => new FabricaInMemory(nombreBase));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(directorioTemporal))
            Directory.Delete(directorioTemporal, recursive: true);
    }
}

/// <summary>Sustituye a <see cref="FabricaContextoBaseDatos"/> con contextos EF Core InMemory (misma base por instancia de prueba).</summary>
public sealed class FabricaInMemory(string nombreBase) : IFabricaContextoBaseDatos
{
    public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() =>
        Task.FromResult<BddEquisignerContext>(new ContextoInMemory(nombreBase));
}

/// <summary>Contexto de Equisigner sobre EF Core InMemory.</summary>
public sealed class ContextoInMemory(string nombreBase) : BddEquisignerContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
}
