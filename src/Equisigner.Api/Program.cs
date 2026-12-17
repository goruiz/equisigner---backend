using Equisigner.Core.Hosting;
using Equisigner.Core.Middleware;
using Equisigner.Core.Opciones;
using Equisigner.Features.FirmaMasiva;
using Equisigner.Features.Firmas;
using Equisigner.Features.Gestion;
using Equisigner.Infrastructure;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Configuración: appsettings.json + appsettings.{Entorno}.json + user-secrets (Development) + variables de entorno.
builder.ConfigurarKestrel();
builder.Services.AddServiciosApi(builder.Configuration, builder.Environment);
builder.Services.AddInfraestructura(builder.Configuration);
builder.Services.AddFirmas(builder.Configuration);
builder.Services.AddFirmaMasiva(builder.Configuration);
builder.Services.AddGestion(builder.Configuration);

var app = builder.Build();

// Pipeline HTTP. El manejo de errores va primero para capturar las excepciones de todo lo demás.
app.UseMiddleware<ManejadorErroresMiddleware>();
app.UseCorsEquisigner();

if (app.Services.GetRequiredService<IOptions<SwaggerOpciones>>().Value.Habilitado)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Punto de extensión para autenticación: añadir aquí app.UseAuthentication(); app.UseAuthorization();
// y aplicar .RequireAuthorization() sobre el grupo "/api" en EndpointsExtension.
app.MapEquisigner();

// Solo en Development: migraciones y datos de ejemplo (usuario administrador, catálogos, solicitudes). No-op en otros entornos.
await app.InicializarDesarrolloAsync();

await app.RunAsync();

/// <summary>Ancla de ensamblado para el registro por convención, FluentValidation y las pruebas de integración.</summary>
public partial class Program { }
