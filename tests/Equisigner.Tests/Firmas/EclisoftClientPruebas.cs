using System.Net;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Firmas;

/// <summary>El cliente HTTP de ECLISOFT debe explicar qué pasó (paso, URL, código HTTP) cuando algo falla.</summary>
public sealed class EclisoftClientPruebas
{
    private static EclisoftClient Cliente(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) => new(new FabricaHttpFalsa(responder));

    private static Task<HttpResponseMessage> Http(HttpStatusCode estado, string cuerpo = "") =>
        Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(cuerpo) });

    [Fact]
    public async Task SinConexion_LanzaEclisoftNoDisponible_ConPasoYUrl()
    {
        var cliente = Cliente(_ => throw new HttpRequestException("No se puede establecer una conexión", new System.Net.Sockets.SocketException(10061)));

        var error = await Assert.ThrowsAsync<EclisoftNoDisponibleException>(() =>
            cliente.AutenticarAsync("http://localhost:5290/eclisoft/auth", "u", "p"));

        Assert.Contains("paso 1", error.Detalle);
        Assert.Contains("http://localhost:5290/eclisoft/auth", error.Detalle);
        Assert.DoesNotContain("localhost", error.Message); // el texto para el firmante no expone URLs
        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    [Fact]
    public async Task TiempoAgotado_LanzaEclisoftNoDisponible()
    {
        var cliente = Cliente(_ => throw new TaskCanceledException("timeout"));

        var error = await Assert.ThrowsAsync<EclisoftNoDisponibleException>(() =>
            cliente.GenerarOtpAsync("https://eclisoft.ejemplo.test/api/generate-otp/", "1001", "token"));

        Assert.Contains("paso 5", error.Detalle);
        Assert.Contains("tiempo límite", error.Detalle);
        Assert.Contains("generate-otp/1001", error.Detalle);
    }

    [Fact]
    public async Task CancelacionDelUsuario_NoSeConfundeConTiempoAgotado()
    {
        using var cancelacion = new CancellationTokenSource();
        await cancelacion.CancelAsync();
        var cliente = Cliente(_ => throw new TaskCanceledException("cancelado", null, cancelacion.Token));

        await Assert.ThrowsAsync<TaskCanceledException>(() =>
            cliente.AutenticarAsync("https://eclisoft.ejemplo.test/api/authenticate", "u", "p", cancelacion.Token));
    }

    [Fact]
    public async Task UrlQueNoEsAbsoluta_SeExplicaSinLlamar()
    {
        var fabrica = new FabricaHttpFalsa(_ => Http(HttpStatusCode.OK));

        var error = await Assert.ThrowsAsync<EclisoftNoDisponibleException>(() =>
            new EclisoftClient(fabrica).CrearSolicitudAsync("api/request", "token", new EclisoftClienteDto()));

        Assert.Contains("paso 2", error.Detalle);
        Assert.Contains("no es una dirección absoluta", error.Detalle);
        Assert.Empty(fabrica.Peticiones);
    }

    [Fact]
    public async Task AutenticacionRechazada_IncluyeElCodigoHttpEnElMensaje()
    {
        var cliente = Cliente(_ => Http(HttpStatusCode.Unauthorized, "{\"detail\":\"Bad credentials\"}"));

        var resultado = await cliente.AutenticarAsync("https://eclisoft.ejemplo.test/api/authenticate", "u", "mala");

        Assert.False(resultado.Exitoso);
        Assert.StartsWith("HTTP 401", resultado.Mensaje);
        Assert.Contains("Bad credentials", resultado.Mensaje);
    }

    [Fact]
    public async Task CrearSolicitudRechazada_IncluyeElCodigoHttpYElCuerpo()
    {
        var cliente = Cliente(_ => Http(HttpStatusCode.BadRequest, "{\"detail\":\"serial_number invalido\"}"));

        var resultado = await cliente.CrearSolicitudAsync("https://eclisoft.ejemplo.test/api/request", "token", new EclisoftClienteDto { Celular = "0991234567" });

        Assert.False(resultado.Exitoso);
        Assert.StartsWith("HTTP 400", resultado.Mensaje);
        Assert.Contains("serial_number invalido", resultado.Mensaje);
    }

    [Fact]
    public async Task FirmaRechazada_IncluyeElCodigoHttp()
    {
        var cliente = Cliente(_ => Http(HttpStatusCode.Forbidden, "OTP incorrecto"));

        var resultado = await cliente.FirmarDocumentoAsync("https://eclisoft.ejemplo.test/api/sign/", "1001", "token", "000000", []);

        Assert.False(resultado.Exitoso);
        Assert.StartsWith("HTTP 403", resultado.Mensaje);
        Assert.Contains("OTP incorrecto", resultado.Mensaje);
    }

    [Fact]
    public async Task ConsultaDelPdfFirmado_Fallida_ExplicaQueHayQueConciliar()
    {
        var cliente = Cliente(_ => Http(HttpStatusCode.NotFound));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
            cliente.ConsultarDocumentoFirmadoAsync("https://eclisoft.ejemplo.test/api/document/", "1001", "token", ["doc-1"]));

        Assert.Contains("signuuid 1001", error.Message);
        Assert.Contains("conciliación manual", error.Message);
        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task Autenticacion_Correcta_DevuelveElToken()
    {
        var cliente = Cliente(_ => Http(HttpStatusCode.OK, "{\"id_token\":\"abc123\",\"otp\":\"111\"}"));

        var resultado = await cliente.AutenticarAsync("https://eclisoft.ejemplo.test/api/authenticate", "u", "p");

        Assert.True(resultado.Exitoso);
        Assert.Equal("abc123", resultado.Datos!.IdToken);
    }
}
