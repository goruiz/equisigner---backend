using System.Text.Json;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Middleware;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Equisigner.Tests.Unitarias;

/// <summary>Traducción de excepciones de dominio a respuestas HTTP por el middleware centralizado.</summary>
public sealed class ManejadorErroresMiddlewarePruebas
{
    private static async Task<(int Estado, JsonElement Cuerpo)> EjecutarAsync(Exception excepcion)
    {
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();
        var middleware = new ManejadorErroresMiddleware(_ => throw excepcion, NullLogger<ManejadorErroresMiddleware>.Instance);

        await middleware.InvokeAsync(contexto);

        contexto.Response.Body.Position = 0;
        var cuerpo = await JsonSerializer.DeserializeAsync<JsonElement>(contexto.Response.Body);
        Assert.Equal("application/json", contexto.Response.ContentType);
        return (contexto.Response.StatusCode, cuerpo);
    }

    [Fact]
    public async Task ReglaNegocio_Responde400ConMensaje()
    {
        var (estado, cuerpo) = await EjecutarAsync(new ReglaNegocioException("Regla violada"));

        Assert.Equal(400, estado);
        Assert.Equal("Regla violada", cuerpo.GetProperty("mensaje").GetString());
        Assert.False(cuerpo.TryGetProperty("errores", out _));
    }

    [Fact]
    public async Task Validacion_Responde400ConLaListaDeErrores()
    {
        var fallos = new List<ValidationFailure> { new("Email", "Email obligatorio"), new("Celular", "Celular invalido") };

        var (estado, cuerpo) = await EjecutarAsync(new ValidacionAppException(fallos));

        Assert.Equal(400, estado);
        Assert.Equal("La solicitud contiene errores de validación.", cuerpo.GetProperty("mensaje").GetString());
        Assert.Equal(["Email obligatorio", "Celular invalido"], cuerpo.GetProperty("errores").EnumerateArray().Select(e => e.GetString()).ToList());
    }

    [Fact]
    public async Task NoEncontrado_Responde404()
    {
        var (estado, cuerpo) = await EjecutarAsync(new NotFoundAppException("Solicitud", 15));

        Assert.Equal(404, estado);
        Assert.Contains("Solicitud", cuerpo.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task KeyNotFound_Responde404()
    {
        var (estado, _) = await EjecutarAsync(new KeyNotFoundException("no existe"));
        Assert.Equal(404, estado);
    }

    [Fact]
    public async Task FirmaEnCurso_Responde503()
    {
        var (estado, cuerpo) = await EjecutarAsync(new FirmaEnCursoException("Otra instancia firma"));

        Assert.Equal(503, estado);
        Assert.Equal("Otra instancia firma", cuerpo.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task ErrorNoControlado_Responde500SinExponerElDetalle()
    {
        var (estado, cuerpo) = await EjecutarAsync(new InvalidOperationException("detalle interno secreto"));

        Assert.Equal(500, estado);
        Assert.Equal("Ocurrió un error interno en el servidor.", cuerpo.GetProperty("mensaje").GetString());
        Assert.DoesNotContain("secreto", cuerpo.ToString());
    }

    [Fact]
    public async Task SolicitudHttpMalFormada_Responde400()
    {
        var (estado, cuerpo) = await EjecutarAsync(new BadHttpRequestException("Failed to read parameter"));

        Assert.Equal(400, estado);
        Assert.DoesNotContain("Failed to read", cuerpo.ToString());
    }

    [Fact]
    public async Task SinExcepcion_NoModificaLaRespuesta()
    {
        var contexto = new DefaultHttpContext();
        var middleware = new ManejadorErroresMiddleware(ctx => { ctx.Response.StatusCode = 204; return Task.CompletedTask; }, NullLogger<ManejadorErroresMiddleware>.Instance);

        await middleware.InvokeAsync(contexto);

        Assert.Equal(204, contexto.Response.StatusCode);
    }
}
