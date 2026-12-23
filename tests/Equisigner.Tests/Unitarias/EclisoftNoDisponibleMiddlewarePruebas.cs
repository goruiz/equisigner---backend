using System.Text.Json;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Equisigner.Tests.Unitarias;

/// <summary>Eclisoft caído: el firmante ve un mensaje seguro (503); el detalle técnico solo se devuelve en Development.</summary>
public sealed class EclisoftNoDisponibleMiddlewarePruebas
{
    private sealed class Entorno(string nombre) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = nombre;
        public string ApplicationName { get; set; } = "Pruebas";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static async Task<(int Estado, JsonElement Cuerpo)> EjecutarAsync(string entorno)
    {
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();
        var excepcion = new EclisoftNoDisponibleException("Eclisoft, paso 1 (autenticar): no se pudo conectar. Llamada: POST http://localhost:5290/eclisoft/auth");
        var middleware = new ManejadorErroresMiddleware(_ => throw excepcion, NullLogger<ManejadorErroresMiddleware>.Instance, new Entorno(entorno));

        await middleware.InvokeAsync(contexto);

        contexto.Response.Body.Position = 0;
        return (contexto.Response.StatusCode, await JsonSerializer.DeserializeAsync<JsonElement>(contexto.Response.Body));
    }

    [Fact]
    public async Task EnProduccion_Responde503ConMensajeSeguro_SinDetalleTecnico()
    {
        var (estado, cuerpo) = await EjecutarAsync("Production");

        Assert.Equal(503, estado);
        Assert.Contains("no está disponible", cuerpo.GetProperty("mensaje").GetString());
        Assert.False(cuerpo.TryGetProperty("detalle", out _));
        Assert.DoesNotContain("localhost", cuerpo.ToString());
    }

    [Fact]
    public async Task EnDevelopment_Responde503ConElDetalleDelPasoYLaUrl()
    {
        var (estado, cuerpo) = await EjecutarAsync("Development");

        Assert.Equal(503, estado);
        Assert.Contains("paso 1", cuerpo.GetProperty("detalle").GetString());
        Assert.Contains("http://localhost:5290/eclisoft/auth", cuerpo.GetProperty("detalle").GetString());
    }
}
