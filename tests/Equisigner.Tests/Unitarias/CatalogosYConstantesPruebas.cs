using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Unitarias;

/// <summary>Resolución de catálogos por código estable y constantes de negocio.</summary>
public sealed class CatalogosYConstantesPruebas
{
    [Fact]
    public async Task ObtenerEstadoId_CodigoExistente_DevuelveElIdDelCatalogo()
    {
        using var fabrica = new EquisignerApiFactory();
        var estado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = CodigosCatalogo.Estados.Firmado, Descripcion = "Firmado" };
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        db.Estados.Add(estado);
        await db.SaveChangesAsync();

        Assert.Equal(estado.Id, await db.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Firmado));
    }

    [Fact]
    public async Task ObtenerEstadoId_CodigoInexistente_LanzaNotFound()
    {
        using var fabrica = new EquisignerApiFactory();
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();

        var error = await Assert.ThrowsAsync<NotFoundAppException>(() => db.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Guardado));
        Assert.Contains(CodigosCatalogo.Estados.Guardado, error.Message);
    }

    [Fact]
    public async Task ObtenerTipoId_ResuelveElCodigoYLanzaNotFoundSiFalta()
    {
        using var fabrica = new EquisignerApiFactory();
        var tipo = new TipoEntidad { Id = Guid.NewGuid(), Codigo = CodigosCatalogo.Tipos.Normal, Descripcion = "Normal" };
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        db.Tipos.Add(tipo);
        await db.SaveChangesAsync();

        Assert.Equal(tipo.Id, await db.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.Normal));
        await Assert.ThrowsAsync<NotFoundAppException>(() => db.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.Maestra));
    }

    [Fact]
    public void PosicionesFirma_TieneLas27PosicionesDeLaRejilla()
    {
        var lista = ConstantesNegocio.PosicionesFirma.Lista;

        Assert.Equal(27, lista.Count);
        Assert.Equal("10,750,150,810", lista[1]);
        Assert.Equal("200,750,340,810", lista[2]);
        Assert.Equal("400,750,540,810", lista[3]);
        Assert.Equal("10,660,150,720", lista[4]);
        Assert.Equal("10,30,150,90", lista[25]);
        Assert.Equal("400,30,540,90", lista[27]);
    }

    [Fact]
    public void CodigosCatalogo_EstadosYTiposSembradosSonUnicos()
    {
        Assert.Equal(CodigosCatalogo.Estados.Todos.Count, CodigosCatalogo.Estados.Todos.Select(e => e.Codigo).Distinct().Count());
        Assert.Equal(CodigosCatalogo.Tipos.Todos.Count, CodigosCatalogo.Tipos.Todos.Select(t => t.Codigo).Distinct().Count());
        Assert.All(CodigosCatalogo.Estados.Todos, e => Assert.True(e.Codigo.Length <= 50));
    }
}
