using System.Net;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Diagnostico;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using Equisigner.Tests.Infra;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Tests.Firmas;

/// <summary>El diagnóstico dice si la firma está lista y por qué no, sin llamar a ningún servicio externo salvo con <c>probar</c>.</summary>
public sealed class DiagnosticoEclisoftPruebas : IDisposable
{
    private readonly EquisignerApiFactory fabrica = new();

    public void Dispose() => fabrica.Dispose();

    private async Task<DiagnosticoEclisoftManejador> PrepararAsync(Func<HttpRequestMessage, Task<HttpResponseMessage>>? responder = null, Action<List<CatalogoCredencialEntidad>>? ajustar = null)
    {
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        await db.Database.EnsureCreatedAsync();
        await SembradoFirmaLocal.SembrarAsync(db, new FirmaLocalOpciones { Habilitado = true });
        if (ajustar is not null)
        {
            var credenciales = await db.CatalogoCredenciales.Where(c => c.Identificador.StartsWith("ECLISOFT")).ToListAsync();
            ajustar(credenciales);
            await db.SaveChangesAsync();
        }

        return new DiagnosticoEclisoftManejador(new CatalogoCredencialesQueryService(fabrica.Fabrica),
            new FabricaHttpFalsa(responder ?? (_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)))));
    }

    [Fact]
    public async Task ConLaSiembraLocal_EstaListo_ApuntandoAlSimulador()
    {
        var manejador = await PrepararAsync();

        var resultado = await manejador.EjecutarAsync(probar: false);

        Assert.True(resultado.Listo);
        Assert.StartsWith("SIMULADOR LOCAL", resultado.Destino);
        Assert.Equal(8, resultado.Credenciales.Count);
        Assert.All(resultado.Credenciales, c => Assert.Empty(c.Problemas));
        Assert.StartsWith("OK", resultado.Resumen[0]);
    }

    [Fact]
    public async Task CredencialFaltante_NoEstaListo_YDiceCual()
    {
        var manejador = await PrepararAsync(ajustar: cs => cs.Single(c => c.Identificador == "ECLISOFTFIRMARDOCUMENTO").Activo = false);

        var resultado = await manejador.EjecutarAsync(probar: false);

        Assert.False(resultado.Listo);
        Assert.Contains(resultado.Resumen, r => r.Contains("ECLISOFTFIRMARDOCUMENTO") && r.Contains("No existe"));
    }

    [Fact]
    public async Task MezclaSimuladorYReal_SeDetectaEnElDestino()
    {
        var manejador = await PrepararAsync(ajustar: cs => cs.Single(c => c.Identificador == "ECLISOFTAUTENTICACION").Url = "https://oneshot-lab.id4ec.com/api/authenticate");

        var resultado = await manejador.EjecutarAsync(probar: false);

        Assert.False(resultado.Listo);
        Assert.StartsWith("MEZCLA", resultado.Destino);
    }

    [Fact]
    public async Task Probar_ConEclisoftQueResponde_ConfirmaConexionYAutenticacion()
    {
        var manejador = await PrepararAsync(responder: peticion => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(peticion.Method == HttpMethod.Post ? "{\"id_token\":\"abcdefghij\",\"otp\":\"1\"}" : "ok")
        }));

        var resultado = await manejador.EjecutarAsync(probar: true);

        Assert.True(resultado.Listo);
        Assert.NotNull(resultado.PruebaAutenticacion);
        Assert.Equal(2, resultado.PruebaAutenticacion!.Count);
        Assert.All(resultado.PruebaAutenticacion, a => Assert.True(a.Exitoso));
        Assert.All(resultado.Credenciales, c => Assert.StartsWith("alcanzable", c.Conexion));
    }

    [Fact]
    public async Task Probar_ConCredencialesRechazadas_NoEstaListo_YMuestraElMotivo()
    {
        var manejador = await PrepararAsync(responder: peticion => Task.FromResult(peticion.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("Bad credentials") }
            : new HttpResponseMessage(HttpStatusCode.OK)));

        var resultado = await manejador.EjecutarAsync(probar: true);

        Assert.False(resultado.Listo);
        Assert.Contains(resultado.Resumen, r => r.Contains("autenticación falló") && r.Contains("HTTP 401"));
    }

    [Fact]
    public async Task Probar_SinConexion_NoEstaListo()
    {
        var manejador = await PrepararAsync(responder: _ => throw new HttpRequestException("No se puede establecer una conexión"));

        var resultado = await manejador.EjecutarAsync(probar: true);

        Assert.False(resultado.Listo);
        Assert.Contains(resultado.Resumen, r => r.Contains("SIN CONEXION"));
    }

    [Fact]
    public async Task ElResultado_NuncaIncluyeLaContrasena()
    {
        var manejador = await PrepararAsync(ajustar: cs => cs.Single(c => c.Identificador == "ECLISOFTAUTENTICACION").Contrasena = "Clave-Unica-9X");

        var json = System.Text.Json.JsonSerializer.Serialize(await manejador.EjecutarAsync(probar: false));

        Assert.DoesNotContain("Clave-Unica-9X", json);
        Assert.Contains("\"TieneContrasena\":true", json);
    }

    [Fact]
    public async Task EnPruebasDeIntegracion_ElEndpointRespondeEnDevelopment()
    {
        await PrepararAsync();
        using var cliente = fabrica.CreateClient();

        using var respuesta = await cliente.GetAsync("/api/equisigner/diagnostico/eclisoft");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("\"listo\":true", await respuesta.Content.ReadAsStringAsync());
    }
}
