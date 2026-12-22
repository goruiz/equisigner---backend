using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Integracion;

/// <summary>Catálogos de solo lectura (Estado, Entidad, Tipo, Aplicación) a través del servidor completo.</summary>
public sealed class CatalogosApiPruebas : IDisposable
{
    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    public CatalogosApiPruebas()
    {
        cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task Estados_DevuelveSoloLosNoEliminados()
    {
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
        {
            db.Estados.AddRange(
                new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "ENVIADO", Descripcion = "Enviado", Activo = true },
                new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "FIRMADO", Descripcion = "Firmado", Activo = false },
                new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "BORRADO", Descripcion = "Borrado", EsEliminado = true });
            await db.SaveChangesAsync();
        }

        var respuesta = await cliente.GetAsync("/api/equisigner/estado");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var descripciones = json.EnumerateArray().Select(e => e.GetProperty("descripcion").GetString()).ToList();
        Assert.Contains("Enviado", descripciones);
        Assert.Contains("Firmado", descripciones);
        Assert.DoesNotContain("Borrado", descripciones);
        var firmado = json.EnumerateArray().Single(e => e.GetProperty("descripcion").GetString() == "Firmado");
        Assert.False(firmado.GetProperty("activo").GetBoolean());
    }

    [Fact]
    public async Task Tipos_DevuelveSoloLosNoEliminados()
    {
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
        {
            db.Tipos.AddRange(
                new TipoEntidad { Id = Guid.NewGuid(), Codigo = "TIPOVISIBLE", Descripcion = "TipoVisible" },
                new TipoEntidad { Id = Guid.NewGuid(), Codigo = "TIPOOCULTO", Descripcion = "TipoOculto", EsEliminado = true });
            await db.SaveChangesAsync();
        }

        var json = await cliente.GetFromJsonAsync<JsonElement>("/api/equisigner/tipo");

        var descripciones = json.EnumerateArray().Select(e => e.GetProperty("descripcion").GetString()).ToList();
        Assert.Contains("TipoVisible", descripciones);
        Assert.DoesNotContain("TipoOculto", descripciones);
    }

    [Fact]
    public async Task Entidades_IncluyenLaDescripcionDeSuAplicacion()
    {
        var aplicacionId = Guid.NewGuid();
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
        {
            db.Aplicaciones.Add(new AplicacionEntidad { Id = aplicacionId, Descripcion = "Aplicacion CRM" });
            db.EntidadesFirma.AddRange(
                new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacionId, Descripcion = "Entidad Visible", MesesVigencia = 12, Clase = 1, SubClase = 2 },
                new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacionId, Descripcion = "Entidad Eliminada", EsEliminado = true });
            await db.SaveChangesAsync();
        }

        var json = await cliente.GetFromJsonAsync<JsonElement>("/api/equisigner/entidad");

        var entidades = json.EnumerateArray().ToList();
        var visible = Assert.Single(entidades, e => e.GetProperty("descripcion").GetString() == "Entidad Visible");
        Assert.Equal("Aplicacion CRM", visible.GetProperty("aplicacionDescripcion").GetString());
        Assert.Equal(12, visible.GetProperty("mesesVigencia").GetInt32());
        Assert.DoesNotContain(entidades, e => e.GetProperty("descripcion").GetString() == "Entidad Eliminada");
    }

    [Fact]
    public async Task Aplicaciones_EndpointDocumentadoDevuelveElCatalogo()
    {
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
        {
            db.Aplicaciones.Add(new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "App catalogo", UrlRedireccion = "https://ejemplo.test", Metodos = "1,2", Activo = true });
            await db.SaveChangesAsync();
        }

        var respuesta = await cliente.GetAsync("/api/equisigner/aplicacion");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(json.EnumerateArray(), a => a.GetProperty("descripcion").GetString() == "App catalogo");
    }
}
