using System.Security.Claims;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using Microsoft.AspNetCore.Http;

namespace Equisigner.Tests.Unitarias;

public sealed class ReglasBasePruebas
{
    [Theory]
    [InlineData(1, 10, 0, 10)]
    [InlineData(2, 10, 10, 10)]
    [InlineData(0, 0, 0, 10)]
    [InlineData(-3, 5, 0, 5)]
    public void ApplyPaging_NormalizaPaginaYTamano(int pagina, int tamano, int primerEsperado, int cantidadEsperada)
    {
        var resultado = Enumerable.Range(0, 100).AsQueryable().ApplyPaging(pagina, tamano).ToList();

        Assert.Equal(cantidadEsperada, resultado.Count);
        Assert.Equal(primerEsperado, resultado[0]);
    }

    [Fact]
    public void TextoUtil_LimpiaValoresInvalidos()
    {
        Assert.Equal("x", TextoUtil.ValorPorDefecto("", "x"));
        Assert.Equal("a", TextoUtil.ValorPorDefecto("a", "x"));
        Assert.Equal(string.Empty, TextoUtil.LimpiarSiIgual(" NULL ", "null"));
        Assert.Equal("dato", TextoUtil.LimpiarSiIgual("dato", "null"));
        Assert.Equal(string.Empty, TextoUtil.LimpiarSiContiene("correo@prueba.com", ["prueba"]));
        Assert.Equal("correo@real.com", TextoUtil.LimpiarSiContiene("correo@real.com", ["prueba"]));
    }

    [Fact]
    public void OpcionesWebhook_AcotanIntentosTimeoutYEspera()
    {
        var opciones = new WebhookConfirmacionFirmaOpciones { MaxIntentos = 99, TimeoutSegundos = 0, EsperaBaseMilisegundos = 500 };

        Assert.Equal(5, opciones.MaxIntentosEfectivo);
        Assert.Equal(TimeSpan.FromSeconds(1), opciones.TimeoutEfectivo);
        Assert.Equal(TimeSpan.FromMilliseconds(500), opciones.EsperaTrasIntento(1));
        Assert.Equal(TimeSpan.FromMilliseconds(2000), opciones.EsperaTrasIntento(3));
    }

    [Fact]
    public void UsuarioActual_LeeIdYEmailDeLosClaims()
    {
        var id = Guid.NewGuid();
        var contexto = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", id.ToString()), new Claim("email", "a@b.test")], "prueba")) };
        var usuario = new UsuarioActualHttp(new HttpContextAccessor { HttpContext = contexto });

        Assert.Equal(id, usuario.ObtenerId());
        Assert.Equal("a@b.test", usuario.ObtenerEmail());
    }

    [Fact]
    public void UsuarioActual_SinSesionDevuelveGuidVacioYEmailNulo()
    {
        var usuario = new UsuarioActualHttp(new HttpContextAccessor());

        Assert.Equal(Guid.Empty, usuario.ObtenerId());
        Assert.Null(usuario.ObtenerEmail());
    }
}
