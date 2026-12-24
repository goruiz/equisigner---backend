using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Equisigner.Tests.Infra;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Equisigner.Tests.Integracion;

/// <summary>Pipeline completo: manejo de errores, Swagger, rutas publicadas y salud.</summary>
public sealed class PipelineApiPruebas : IDisposable
{
    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    public PipelineApiPruebas()
    {
        cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task Salud_RespondeSaludable()
    {
        var respuesta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Healthy", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ObtenerEntidadFirmaInexistente_ElMiddlewareResponde404ConMensaje()
    {
        var respuesta = await cliente.GetAsync($"/api/firma-masiva/entidades/{Guid.NewGuid()}");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task HtmlToPdfSinHtml_ElMiddlewareResponde400ConErrores()
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/varios/html-to-pdf", new { html = "" });
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.True(json.GetProperty("errores").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Swagger_ListaLosEndpointsDeFirmasYFirmaMasiva()
    {
        var respuesta = await cliente.GetAsync("/swagger/v1/swagger.json");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var rutas = json.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("/api/equisigner/estado", rutas);
        Assert.Contains("/api/equisigner/solicitud", rutas);
        Assert.Contains("/api/equisigner/certificado", rutas);
        Assert.Contains("/api/firma-masiva/envios", rutas);
        Assert.Contains("/api/varios/html-to-pdf", rutas);
        Assert.DoesNotContain(rutas, r => r.StartsWith("/api/gestion", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rutas_NoTienenDuplicadosNiNombresRepetidos()
    {
        var entradas = fabrica.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        var claves = entradas
            .Select(e => string.Join(',', e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods ?? []) + " " + e.RoutePattern.RawText!.ToLowerInvariant())
            .ToList();
        Assert.Equal(claves.Count, claves.Distinct().Count());

        var nombres = entradas.Select(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName).Where(n => n is not null).ToList();
        Assert.Equal(nombres.Count, nombres.Distinct().Count());
        // Rutas de la API: Firmas, Gestion, firma masiva, firma publica y los diagnosticos de Eclisoft y correo (solo Development); sin las de ETL ni migracion de almacen, ya eliminadas.
        Assert.Equal(77, entradas.Count(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task CorsConfigurado_PermiteElOrigenDeDesarrolloYNoOtros()
    {
        using var permitido = new HttpRequestMessage(HttpMethod.Get, "/health");
        permitido.Headers.Add("Origin", "http://localhost:4200");
        using var rPermitido = await cliente.SendAsync(permitido);
        Assert.Equal("http://localhost:4200", rPermitido.Headers.GetValues("Access-Control-Allow-Origin").Single());

        using var ajeno = new HttpRequestMessage(HttpMethod.Get, "/health");
        ajeno.Headers.Add("Origin", "http://sitio-ajeno.test");
        using var rAjeno = await cliente.SendAsync(ajeno);
        Assert.False(rAjeno.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
