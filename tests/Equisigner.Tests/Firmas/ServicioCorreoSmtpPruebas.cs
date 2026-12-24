using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.Correo;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Equisigner.Tests.Firmas;

/// <summary>Configuración y armado del correo SMTP (Resend por defecto).</summary>
public sealed class ServicioCorreoSmtpPruebas
{
    private static ServicioCorreoSmtp.ConfiguracionSmtp Configuracion(string remitente = "firmas@ejemplo.test", string nombre = "")
        => new("smtp.resend.com", 465, "resend", "re_clave", remitente, nombre, 100);

    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(2465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    [InlineData(2587, SecureSocketOptions.StartTls)]
    [InlineData(25, SecureSocketOptions.StartTls)]
    public void OpcionesSeguridad_SegunPuerto(int puerto, SecureSocketOptions esperado)
        => Assert.Equal(esperado, ServicioCorreoSmtp.OpcionesSeguridad(puerto));

    [Fact]
    public void ConstruirMensaje_ArmaRemitenteDestinatariosYAdjuntos()
    {
        var mensaje = new MensajeCorreo("a@ejemplo.test, b@ejemplo.test ,", "Asunto ñ", "<p>Hola</p>",
            [new AdjuntoCorreo("doc.pdf", [1, 2, 3])]);

        var mime = ServicioCorreoSmtp.ConstruirMensaje(mensaje, Configuracion(nombre: "Equisigner"));

        Assert.Equal("Equisigner", mime.From.Mailboxes.Single().Name);
        Assert.Equal("firmas@ejemplo.test", mime.From.Mailboxes.Single().Address);
        Assert.Equal(["a@ejemplo.test", "b@ejemplo.test"], mime.To.Mailboxes.Select(m => m.Address));
        Assert.Equal("Asunto ñ", mime.Subject);
        Assert.Equal("<p>Hola</p>", mime.HtmlBody);
        Assert.Equal("doc.pdf", mime.Attachments.Single().ContentDisposition?.FileName);
    }

    [Fact]
    public void ConstruirMensaje_SinRemitente_FallaConMensajeClaro()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => ServicioCorreoSmtp.ConstruirMensaje(new MensajeCorreo("a@ejemplo.test", "x", "y"), Configuracion(remitente: "")));
        Assert.Contains("Smtp:Remitente", ex.Message);
    }

    [Fact]
    public void ConstruirMensaje_SinDestinatarios_Falla()
        => Assert.Throws<InvalidOperationException>(() => ServicioCorreoSmtp.ConstruirMensaje(new MensajeCorreo(" , ", "x", "y"), Configuracion()));

    [Fact]
    public void Opciones_Configurado_RequiereHostYContrasena()
    {
        Assert.False(new CorreoOpciones { Host = "smtp.resend.com" }.Configurado);
        Assert.False(new CorreoOpciones { Contrasena = "re_clave" }.Configurado);
        Assert.True(new CorreoOpciones { Host = "smtp.resend.com", Contrasena = "re_clave" }.Configurado);
    }

    [Fact]
    public async Task EnviarAsync_SinConfiguracionNiCredencial_FallaIndicandoQueConfigurar()
    {
        var servicio = new ServicioCorreoSmtp(Options.Create(new CorreoOpciones()), new CatalogoVacio(), NullLogger<ServicioCorreoSmtp>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => servicio.EnviarAsync(new MensajeCorreo("a@ejemplo.test", "x", "y")));

        Assert.Contains("Smtp:Contrasena", ex.Message);
    }

    private sealed class CatalogoVacio : ICatalogoCredencialesQueryService
    {
        public Task<CatalogoCredencialEntidad> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default) => Task.FromResult<CatalogoCredencialEntidad>(null);
    }
}
