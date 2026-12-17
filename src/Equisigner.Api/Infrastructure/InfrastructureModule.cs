using Equisigner.Core.Opciones;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using FluentValidation;
using Hangfire;
using Hangfire.InMemory;

namespace Equisigner.Infrastructure;

/// <summary>
/// Registro de la infraestructura compartida: persistencia (EF Core/SQL Server), almacén de documentos,
/// cliente Gotenberg, trabajos en segundo plano (Hangfire) y validadores de FluentValidation.
/// </summary>
public static class InfrastructureModule
{
    /// <summary>Registra la infraestructura compartida por los módulos.</summary>
    public static IServiceCollection AddInfraestructura(this IServiceCollection services, IConfiguration configuracion)
    {
        // Persistencia
        services.AddScoped<IFabricaContextoBaseDatos, FabricaContextoBaseDatos>();
        services.AddOptions<DesarrolloOpciones>().Bind(configuracion.GetSection(DesarrolloOpciones.Seccion));

        // Almacén de documentos (carpeta compartida)
        services.AddOptions<AlmacenDocumentosOpciones>()
            .Bind(configuracion.GetSection(AlmacenDocumentosOpciones.Seccion))
            .Validate(o => !string.IsNullOrWhiteSpace(o.RutaRaiz), "AlmacenDocumentos:RutaRaiz es obligatoria.")
            .ValidateOnStart();
        services.AddSingleton<IAlmacenDocumentos, AlmacenDocumentosCarpetaCompartida>();

        // Gotenberg (conversión HTML a PDF)
        services.AddOptions<GotenbergOpciones>()
            .Bind(configuracion.GetSection(GotenbergOpciones.Seccion))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Gotenberg:Url debe ser una URL absoluta.")
            .ValidateOnStart();
        var urlGotenberg = configuracion.GetSection(GotenbergOpciones.Seccion).Get<GotenbergOpciones>()?.Url;
        services.AddHttpClient("Gotenberg", cliente =>
        {
            if (Uri.TryCreate(urlGotenberg, UriKind.Absolute, out var uri))
                cliente.BaseAddress = uri;
        });

        // FluentValidation: validadores de todos los casos de uso del ensamblado
        services.AddValidatorsFromAssemblyContaining<Program>();

        services.AddHangfireEquisigner(configuracion);
        return services;
    }

    private static IServiceCollection AddHangfireEquisigner(this IServiceCollection services, IConfiguration configuracion)
    {
        var opciones = configuracion.GetSection(HangfireOpciones.Seccion).Get<HangfireOpciones>() ?? new HangfireOpciones();
        services.AddOptions<HangfireOpciones>().Bind(configuracion.GetSection(HangfireOpciones.Seccion));

        services.AddHangfire(config =>
        {
            config.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
                  .UseSimpleAssemblyNameTypeSerializer()
                  .UseRecommendedSerializerSettings();

            if (string.Equals(opciones.Almacenamiento, "InMemory", StringComparison.OrdinalIgnoreCase))
            {
                config.UseInMemoryStorage();
            }
            else
            {
                var cadena = configuracion.GetConnectionString(FabricaContextoBaseDatos.NombreCadenaConexion)
                    ?? throw new InvalidOperationException(
                        $"Hangfire requiere 'ConnectionStrings:{FabricaContextoBaseDatos.NombreCadenaConexion}' (o Hangfire:Almacenamiento=InMemory en desarrollo).");
                config.UseSqlServerStorage(cadena);
            }
        });

        // Firma Masiva encola en su propia cola; el servidor debe seguir escuchando "default" para el resto de trabajos.
        services.AddHangfireServer(servidor => servidor.Queues = opciones.Colas);
        return services;
    }
}
