using System.Text.Json.Serialization;
using Equisigner.Core.Opciones;
using Equisigner.Core.Seguridad;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.OpenApi;

namespace Equisigner.Core.Hosting;

/// <summary>
/// Servicios transversales de la API: CORS, Swagger, serialización JSON, límites de carga y manejadores por convención.
/// </summary>
public static class ServiciosApiExtension
{
    private const string PoliticaCors = "Equisigner";

    /// <summary>Registra las opciones tipadas y los servicios transversales de la API.</summary>
    public static IServiceCollection AddServiciosApi(this IServiceCollection services, IConfiguration configuracion, IHostEnvironment entorno)
    {
        services.AddOptions<CorsOpciones>().Bind(configuracion.GetSection(CorsOpciones.Seccion));
        services.AddOptions<SwaggerOpciones>().Bind(configuracion.GetSection(SwaggerOpciones.Seccion));
        services.AddOptions<LimitesOpciones>().Bind(configuracion.GetSection(LimitesOpciones.Seccion))
            .Validate(o => o.MaxTamanoCuerpoBytes > 0, "Limites:MaxTamanoCuerpoBytes debe ser mayor que cero.");

        var cors = configuracion.GetSection(CorsOpciones.Seccion).Get<CorsOpciones>() ?? new CorsOpciones();
        services.AddCors(opciones => opciones.AddPolicy(PoliticaCors, politica =>
        {
            if (cors.OrigenesPermitidos.Length > 0)
                politica.WithOrigins(cors.OrigenesPermitidos).AllowAnyMethod().AllowAnyHeader();
        }));

        services.AddHttpClient();
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
        services.AddHealthChecks();

        var limites = configuracion.GetSection(LimitesOpciones.Seccion).Get<LimitesOpciones>() ?? new LimitesOpciones();
        services.Configure<FormOptions>(opciones =>
        {
            opciones.ValueLengthLimit = int.MaxValue;
            opciones.MultipartBodyLengthLimit = limites.MaxTamanoCuerpoBytes;
            opciones.MultipartHeadersLengthLimit = int.MaxValue;
        });

        services.ConfigureHttpJsonOptions(opciones =>
        {
            opciones.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            opciones.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(opciones =>
            opciones.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = $"API Equisigner - {entorno.EnvironmentName}",
                Version = "v1"
            }));

        services.AgregarManejadoresPorConvencion();
        return services;
    }

    /// <summary>Configura el límite de tamaño de petición de Kestrel.</summary>
    public static WebApplicationBuilder ConfigurarKestrel(this WebApplicationBuilder builder)
    {
        var limites = builder.Configuration.GetSection(LimitesOpciones.Seccion).Get<LimitesOpciones>() ?? new LimitesOpciones();
        builder.WebHost.ConfigureKestrel(opciones => opciones.Limits.MaxRequestBodySize = limites.MaxTamanoCuerpoBytes);
        return builder;
    }

    /// <summary>Aplica la política de CORS configurada en <c>Cors:OrigenesPermitidos</c>.</summary>
    public static IApplicationBuilder UseCorsEquisigner(this IApplicationBuilder app) => app.UseCors(PoliticaCors);

    /// <summary>
    /// Registra como <c>Scoped</c> todas las clases del ensamblado cuyo nombre termine en "Manejador" (patrón Vertical Slice).
    /// Necesario para que Minimal API las inyecte como servicio en el endpoint en lugar de inferirlas como cuerpo de la petición.
    /// </summary>
    private static IServiceCollection AgregarManejadoresPorConvencion(this IServiceCollection services)
    {
        var tiposManejador = typeof(Program).Assembly
            .GetTypes()
            .Where(tipo => tipo is { IsClass: true, IsAbstract: false }
                           && tipo.Name.EndsWith("Manejador", StringComparison.Ordinal));

        foreach (var tipoManejador in tiposManejador)
            services.AddScoped(tipoManejador);

        return services;
    }
}
