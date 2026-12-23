using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

namespace Equisigner.Tests.Firmas;

/// <summary>Reglas puras del flujo de firma con ECLISOFT: validación de credenciales, OTP y nombre del PDF.</summary>
public sealed class ReglasEclisoftPruebas
{
    private static CatalogoCredencialEntidad Cred(string identificador, string? url, string? usuario = null, string? contrasena = null, string? otp = null) =>
        new() { Identificador = identificador, Url = url, Usuario = usuario, Contrasena = contrasena, Otp = otp };

    /// <summary>Las 8 credenciales correctas apuntando a un mismo host.</summary>
    private static Dictionary<string, CatalogoCredencialEntidad?> Completas(string host = "https://eclisoft.ejemplo.test")
    {
        var d = new Dictionary<string, CatalogoCredencialEntidad?>();
        foreach (var r in ReglasEclisoft.Todas)
            d[r.Identificador] = Cred(r.Identificador, $"{host}/api/{r.Identificador.ToLowerInvariant()}{(r.AgregaSignUuid ? "/" : "")}",
                r.EsAutenticacion ? "usuario" : null, r.EsAutenticacion ? "clave" : null, r.EsAutenticacion ? "123456" : null);
        return d;
    }

    [Fact]
    public void Validar_ConfiguracionCompleta_NoTieneProblemas() =>
        Assert.Empty(ReglasEclisoft.Validar(ReglasEclisoft.Todas, Completas()));

    [Fact]
    public void Validar_CredencialInexistenteOInactiva_EsError()
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.SubirImagen] = null;

        var problema = Assert.Single(ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales));

        Assert.True(problema.EsError);
        Assert.Equal(ReglasEclisoft.SubirImagen, problema.Identificador);
        Assert.Contains("No existe", problema.Mensaje);
    }

    [Theory]
    [InlineData("", "vacía")]
    [InlineData("no-es-una-url", "no es una dirección http/https válida")]
    [InlineData("ftp://servidor/api/", "no es una dirección http/https válida")]
    public void Validar_UrlInvalida_EsError(string url, string fragmento)
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.CrearSolicitud] = Cred(ReglasEclisoft.CrearSolicitud, url);

        var problema = Assert.Single(ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales));

        Assert.True(problema.EsError);
        Assert.Contains(fragmento, problema.Mensaje);
    }

    [Fact]
    public void Validar_UrlConSignUuidSinBarraFinal_EsError_PorqueQuedariaPegadoAlNumero()
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.SubirDocumento] = Cred(ReglasEclisoft.SubirDocumento, "https://eclisoft.ejemplo.test/api/upload-document");

        var problema = Assert.Single(ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales));

        Assert.True(problema.EsError);
        Assert.Contains("terminar en '/'", problema.Mensaje);
        Assert.Contains("upload-document1001", problema.Mensaje);
    }

    [Fact]
    public void Validar_CrearSolicitudSinBarraFinal_EsCorrecto() =>
        Assert.Empty(ReglasEclisoft.Validar([ReglasEclisoft.Todas.Single(r => r.Identificador == ReglasEclisoft.CrearSolicitud)],
            new Dictionary<string, CatalogoCredencialEntidad?> { [ReglasEclisoft.CrearSolicitud] = Cred(ReglasEclisoft.CrearSolicitud, "https://eclisoft.ejemplo.test/api/request") }));

    [Fact]
    public void Validar_AutenticacionSinUsuarioNiClave_ReportaAmbos()
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.AutenticacionSinOtp] = Cred(ReglasEclisoft.AutenticacionSinOtp, "https://eclisoft.ejemplo.test/api/authenticate", otp: "1");

        var problemas = ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales);

        Assert.Equal(2, problemas.Count(p => p.EsError));
        Assert.Contains(problemas, p => p.Mensaje.Contains("Usuario"));
        Assert.Contains(problemas, p => p.Mensaje.Contains("Contrasena"));
    }

    [Fact]
    public void Validar_OtpVacioEnAutenticacion_EsSoloAdvertencia()
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.AutenticacionConOtp] = Cred(ReglasEclisoft.AutenticacionConOtp, "https://eclisoft.ejemplo.test/api/authenticate", "u", "c", otp: null);

        var problema = Assert.Single(ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales));

        Assert.False(problema.EsError);
        Assert.Contains("Otp está vacía", problema.Mensaje);
    }

    [Fact]
    public void Validar_MezclaSimuladorLocalConEclisoftReal_EsError()
    {
        var credenciales = Completas();
        credenciales[ReglasEclisoft.FirmarDocumento] = Cred(ReglasEclisoft.FirmarDocumento, "http://localhost:5290/eclisoft/firmar/");

        var problema = Assert.Single(ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales));

        Assert.True(problema.EsError);
        Assert.Contains("localhost", problema.Mensaje);
    }

    [Fact]
    public void ParaFirma_UsaSoloUnaAutenticacion_SegunLaEntidad()
    {
        var sinOtp = ReglasEclisoft.ParaFirma(requiereOtp: false).Select(r => r.Identificador).ToList();
        var conOtp = ReglasEclisoft.ParaFirma(requiereOtp: true).Select(r => r.Identificador).ToList();

        Assert.Equal(7, sinOtp.Count);
        Assert.Contains(ReglasEclisoft.AutenticacionSinOtp, sinOtp);
        Assert.DoesNotContain(ReglasEclisoft.AutenticacionConOtp, sinOtp);
        Assert.Contains(ReglasEclisoft.AutenticacionConOtp, conOtp);
        Assert.DoesNotContain(ReglasEclisoft.AutenticacionSinOtp, conOtp);
    }

    [Theory]
    [InlineData("123456", "999", "123456")]      // el de la credencial manda
    [InlineData("", "654321", "654321")]         // credencial vacía: el que digitó el cliente
    [InlineData(null, " 654321 ", "654321")]
    [InlineData(" ", null, null)]                // ninguno: no se puede firmar
    [InlineData(null, "", null)]
    public void ElegirOtp_PrefiereLaCredencialYSinElLaDelCliente(string? credencial, string? cliente, string? esperado) =>
        Assert.Equal(esperado, ReglasEclisoft.ElegirOtp(credencial, cliente));

    [Theory]
    [InlineData("CONTRATO", ".pdf", "CONTRATO.pdf")]          // la extensión se guarda con punto: antes salía "CONTRATO..pdf"
    [InlineData("CONTRATO", "pdf", "CONTRATO.pdf")]
    [InlineData("CONTRATO", "", "CONTRATO.pdf")]
    [InlineData("CONTRATO.pdf", ".pdf", "CONTRATO.pdf")]
    [InlineData("1234 - CONTRATO - 2026", ".PDF", "1234 - CONTRATO - 2026.PDF")]
    [InlineData(null, ".pdf", "documento.pdf")]
    public void NombreArchivo_NuncaTieneDoblePunto(string? nombre, string? extension, string esperado)
    {
        var resultado = ReglasEclisoft.NombreArchivo(nombre, extension);

        Assert.Equal(esperado, resultado);
        Assert.DoesNotContain("..", resultado);
    }

    [Theory]
    [InlineData("...", true)]
    [InlineData("  ", true)]
    [InlineData(null, true)]
    [InlineData("MARIA", false)]
    public void EsRelleno_DetectaLosDatosPorDefectoDeLaApi(string? valor, bool esperado) =>
        Assert.Equal(esperado, ReglasEclisoft.EsRelleno(valor));
}
