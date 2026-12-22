using Equisigner.Infrastructure.Persistence.Desarrollo;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Tests.Infra;

/// <summary>Siembra de desarrollo para probar la firma y el correo en local.</summary>
public sealed class SembradoFirmaLocalPruebas
{
    private static FirmaLocalOpciones Opciones(bool conSmtp = false) => new()
    {
        Habilitado = true,
        Smtp = conSmtp ? new FirmaLocalSmtpOpciones { Host = "smtp.ejemplo.test", Puerto = 465, Usuario = "usuario@ejemplo.test", Contrasena = "x" } : new()
    };

    [Fact]
    public async Task Sembrar_CreaCredencialesPlantillasYEntidades_YEsIdempotente()
    {
        using var fabrica = new EquisignerApiFactory();
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        await db.Database.EnsureCreatedAsync(); // aplica la siembra HasData de los catálogos base

        var primera = await SembradoFirmaLocal.SembrarAsync(db, Opciones(conSmtp: true));
        var segunda = await SembradoFirmaLocal.SembrarAsync(db, Opciones(conSmtp: true));

        Assert.True(primera > 0);
        Assert.Equal(0, segunda);
        var identificadores = await db.CatalogoCredenciales.Select(c => c.Identificador).ToListAsync();
        foreach (var esperado in new[]
                 {
                     "ECLISOFTAUTENTICACION", "ECLISOFTAUTENTICACIONOTP", "ECLISOFTCREARSOLICITUD", "ECLISOFTSUBIRDOCUMENTO", "ECLISOFTSUBIRIMAGEN",
                     "ECLISOFTGENERAROTP", "ECLISOFTFIRMARDOCUMENTO", "ECLISOFTCONSULTARDOCUMENTOFIRMADO", "EQUISIGNERFIRMASIMPLE", "ENVIOCORREOELECTRONICO",
                     "PLANTILLACORREOELECTRONICOSOLICITUD", "PLANTILLACORREOELECTRONICOFIRMADO", "PLANTILLACORREOELECTRONICORECHAZADO",
                     "PLANTILLACORREOELECTRONICONOTIFICANTES", "PLANTILLACORREOELECTRONICONOTIFICANTESEXITO"
                 })
            Assert.Single(identificadores, esperado);

        var entidades = await db.EntidadesFirma.Where(e => e.Codigo == SembradoFirmaLocal.CodigoEntidadSinOtp || e.Codigo == SembradoFirmaLocal.CodigoEntidadConOtp)
            .Include(e => e.Aplicacion).OrderBy(e => e.Codigo).ToListAsync();
        Assert.Equal([1, 0], entidades.Select(e => e.Otp));
        Assert.All(entidades, e => Assert.Equal(SembradoFirmaLocal.DescripcionAplicacion, e.Aplicacion!.Descripcion));
        Assert.Contains(await db.Estados.Select(e => e.Codigo).ToListAsync(), c => c == Equisigner.Core.Utilitarios.CodigosCatalogo.Estados.Firmado);
    }

    [Fact]
    public async Task Sembrar_SinHostSmtp_NoCreaLaCredencialDeCorreo()
    {
        using var fabrica = new EquisignerApiFactory();
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();

        await SembradoFirmaLocal.SembrarAsync(db, Opciones(conSmtp: false));

        Assert.DoesNotContain("ENVIOCORREOELECTRONICO", await db.CatalogoCredenciales.Select(c => c.Identificador).ToListAsync());
    }

    [Fact]
    public async Task Sembrar_SmtpGuardaHostPuertoYRemitente_ySobrescribirActualiza()
    {
        using var fabrica = new EquisignerApiFactory();
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        await SembradoFirmaLocal.SembrarAsync(db, Opciones(conSmtp: true));

        var smtp = await db.CatalogoCredenciales.SingleAsync(c => c.Identificador == "ENVIOCORREOELECTRONICO");
        Assert.Equal("smtp.ejemplo.test", smtp.Url);
        Assert.Equal("465", smtp.Token);
        Assert.Equal("usuario@ejemplo.test", smtp.Otp);

        var nuevas = Opciones(conSmtp: true);
        nuevas.Smtp.Host = "otro.ejemplo.test";
        await SembradoFirmaLocal.SembrarAsync(db, nuevas);
        Assert.Equal("smtp.ejemplo.test", (await db.CatalogoCredenciales.SingleAsync(c => c.Identificador == "ENVIOCORREOELECTRONICO")).Url);

        nuevas.Sobrescribir = true;
        await SembradoFirmaLocal.SembrarAsync(db, nuevas);
        Assert.Equal("otro.ejemplo.test", (await db.CatalogoCredenciales.SingleAsync(c => c.Identificador == "ENVIOCORREOELECTRONICO")).Url);
    }

    [Fact]
    public void UrlEclisoft_DerivaDeLaBaseYTerminaEnBarraLasOperacionesConSignUuid()
    {
        var e = new FirmaLocalEclisoftOpciones { BaseUrl = "http://localhost:5290/" };
        Assert.Equal("http://localhost:5290/eclisoft/auth", SembradoFirmaLocal.UrlEclisoft(e, "Autenticacion"));
        Assert.Equal("http://localhost:5290/eclisoft/documento/", SembradoFirmaLocal.UrlEclisoft(e, "SubirDocumento"));

        e.Urls["FirmarDocumento"] = "https://eclisoft.ejemplo.test/api/sign";
        Assert.Equal("https://eclisoft.ejemplo.test/api/sign/", SembradoFirmaLocal.UrlEclisoft(e, "FirmarDocumento"));
    }

    [Fact]
    public void Plantillas_UsanLosMarcadoresQueReemplazaElCodigo()
    {
        var html = SembradoFirmaLocal.PlantillaHtml("PLANTILLACORREOELECTRONICOSOLICITUD", "Solicitud");
        foreach (var marcador in new[] { "[NOMBRECLIENTE]", "[ENTIDAD]", "[DETALLE]", "[LINK]", "[EMAIL]", "[EMAILSOLICITANTE]", "[USUARIO]" })
            Assert.Contains(marcador, html);
        Assert.DoesNotContain("[LINK]", SembradoFirmaLocal.PlantillaHtml("PLANTILLACORREOELECTRONICOFIRMADO", "Firmado"));
    }
}
