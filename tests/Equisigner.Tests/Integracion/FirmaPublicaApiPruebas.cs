using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.FirmaPublica;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Integracion;

/// <summary>Endpoints públicos de la página de firma: estados, documentos, validaciones previas a firmar y rechazo.</summary>
public sealed class FirmaPublicaApiPruebas : IDisposable
{
    private static readonly byte[] Pdf = "%PDF-1.4\n%prueba\n%%EOF\n"u8.ToArray();

    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;
    private readonly Dictionary<string, EstadoEntidad> estados = [];
    private readonly Guid entidadSinOtp = Guid.NewGuid();
    private readonly Guid entidadConOtp = Guid.NewGuid();
    private Guid tipoNormal;

    public FirmaPublicaApiPruebas() => cliente = fabrica.CreateClient();

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    private async Task SembrarCatalogosAsync()
    {
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        foreach (var codigo in new[] { CodigosCatalogo.Estados.Guardado, CodigosCatalogo.Estados.Enviado, CodigosCatalogo.Estados.Firmado, CodigosCatalogo.Estados.Rechazado, CodigosCatalogo.Estados.Cancelado })
        {
            var estado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = codigo, Descripcion = $"Estado {codigo}" };
            estados[codigo] = estado;
            db.Estados.Add(estado);
        }

        var tipo = new TipoEntidad { Id = Guid.NewGuid(), Codigo = CodigosCatalogo.Tipos.Normal, Descripcion = "Normal" };
        tipoNormal = tipo.Id;
        db.Tipos.Add(tipo);

        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), CodigoIntegracion = 7, Descripcion = "App" };
        db.Aplicaciones.Add(aplicacion);
        db.EntidadesFirma.Add(new EntidadFirmaEntidad { Id = entidadSinOtp, AplicacionId = aplicacion.Id, Codigo = "PRUEBA_SIN_OTP", Descripcion = "Contrato", MesesVigencia = 1, Otp = 0 });
        db.EntidadesFirma.Add(new EntidadFirmaEntidad { Id = entidadConOtp, AplicacionId = aplicacion.Id, Codigo = "PRUEBA_CON_OTP", Descripcion = "Contrato OTP", MesesVigencia = 1, Otp = 1 });
        db.Clientes.Add(new ClienteEntidad { Id = Guid.NewGuid(), Identificacion = "0912345678", Nombres = "Ana", ApellidoPaterno = "Pérez" });
        await db.SaveChangesAsync();
    }

    private async Task<(Guid Id, Guid DocumentoId)> CrearSolicitudAsync(string estadoCodigo, Guid? entidad = null, DateTime? vigencia = null, Guid? idDependiente = null, Guid? id = null, int solicitudValida = 0, bool conDocumento = true)
    {
        var solicitud = new SolicitudEntidad
        {
            Id = id ?? Guid.NewGuid(), EstadoId = estados[estadoCodigo].Id, EntidadId = entidad ?? entidadSinOtp, TipoId = tipoNormal,
            Identificacion = "0912345678", Email = "ana.perez@ejemplo.test", Celular = "0991234567", Codigo = "COD-1", SignUuid = "", DocId = "",
            FechaIngreso = FechaEcuador.Ahora, FechaVigencia = vigencia ?? FechaEcuador.Ahora.AddDays(10), SolicitudValida = solicitudValida,
            MotivoRechazo = estadoCodigo == CodigosCatalogo.Estados.Rechazado ? "No estoy de acuerdo" : string.Empty
        };
        solicitud.IdDependiente = idDependiente ?? solicitud.Id;

        var documento = new DocumentoEntidad { Id = Guid.NewGuid(), SolicitudId = solicitud.Id, Nombre = "contrato", Extension = ".pdf", Tipo = "application/pdf", Activo = true, FechaCreacion = FechaEcuador.Ahora };
        if (conDocumento)
            await documento.GuardarContenidoAsync(fabrica.Almacen, solicitud.Id, Pdf);
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        db.Solicitudes.Add(solicitud);
        if (conDocumento)
            db.Documentos.Add(documento);
        await db.SaveChangesAsync();
        return (solicitud.Id, documento.Id);
    }

    private async Task<JsonElement> ConsultarAsync(Guid id)
    {
        var respuesta = await cliente.GetAsync($"/api/equisigner/firma-publica/{id}");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Consulta_Pendiente_DevuelveDatosEnmascaradosYDocumentosSinExponerContactoCompleto()
    {
        await SembrarCatalogosAsync();
        var (id, documentoId) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);

        var json = await ConsultarAsync(id);

        Assert.Equal("Pendiente", json.GetProperty("estado").GetString());
        Assert.Equal("Contrato", json.GetProperty("entidad").GetString());
        Assert.Equal("Ana Pérez", json.GetProperty("nombreFirmante").GetString());
        Assert.Equal("*******678", json.GetProperty("identificacionEnmascarada").GetString());
        Assert.Equal("a***@ejemplo.test", json.GetProperty("emailEnmascarado").GetString());
        Assert.False(json.GetProperty("requiereOtp").GetBoolean());
        Assert.True(json.GetProperty("puedeFirmar").GetBoolean());
        Assert.Equal(documentoId, json.GetProperty("documentos")[0].GetProperty("id").GetGuid());
        var texto = json.GetRawText();
        Assert.DoesNotContain("0912345678", texto);
        Assert.DoesNotContain("ana.perez", texto);
        Assert.DoesNotContain("0991234567", texto);
        Assert.DoesNotContain("signUuid", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Consulta_GuidInexistente_Devuelve404()
    {
        await SembrarCatalogosAsync();
        var respuesta = await cliente.GetAsync($"/api/equisigner/firma-publica/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Consulta_Vencida_NoPermiteFirmar()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Guardado, vigencia: FechaEcuador.Ahora.AddDays(-1));

        var json = await ConsultarAsync(id);

        Assert.Equal("Vencida", json.GetProperty("estado").GetString());
        Assert.False(json.GetProperty("puedeFirmar").GetBoolean());
    }

    [Fact]
    public async Task Consulta_ConFilaFirmada_EstadoFirmadaConDocumentosDeLaFilaFirmada()
    {
        await SembrarCatalogosAsync();
        var (raiz, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, solicitudValida: 1);
        var (firmada, documentoFirmado) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Firmado, idDependiente: raiz);

        var json = await ConsultarAsync(raiz);

        Assert.Equal("Firmada", json.GetProperty("estado").GetString());
        Assert.NotEqual(JsonValueKind.Null, json.GetProperty("fechaResultado").ValueKind);
        Assert.False(json.GetProperty("puedeFirmar").GetBoolean());
        Assert.Equal(documentoFirmado, json.GetProperty("documentos")[0].GetProperty("id").GetGuid());
        Assert.NotEqual(firmada, raiz);
    }

    [Fact]
    public async Task Consulta_RechazadaYAnulada_MuestranElEstadoCorrespondienteSinDocumentos()
    {
        await SembrarCatalogosAsync();
        var (rechazada, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, solicitudValida: 1);
        await CrearSolicitudAsync(CodigosCatalogo.Estados.Rechazado, idDependiente: rechazada);
        var (anulada, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, solicitudValida: 1);
        await CrearSolicitudAsync(CodigosCatalogo.Estados.Cancelado, idDependiente: anulada);

        var jsonRechazada = await ConsultarAsync(rechazada);
        var jsonAnulada = await ConsultarAsync(anulada);

        Assert.Equal("Rechazada", jsonRechazada.GetProperty("estado").GetString());
        Assert.Equal("No estoy de acuerdo", jsonRechazada.GetProperty("motivoRechazo").GetString());
        Assert.Empty(jsonRechazada.GetProperty("documentos").EnumerateArray());
        Assert.Equal("Anulada", jsonAnulada.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Documento_SoloSeEntregaSiPerteneceALaSolicitudDelEnlace()
    {
        await SembrarCatalogosAsync();
        var (id, documentoId) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);
        var (_, ajeno) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);

        var correcto = await cliente.GetAsync($"/api/equisigner/firma-publica/{id}/documentos/{documentoId}");
        var otro = await cliente.GetAsync($"/api/equisigner/firma-publica/{id}/documentos/{ajeno}");
        var descarga = await cliente.GetAsync($"/api/equisigner/firma-publica/{id}/documentos/{documentoId}?descargar=true");

        Assert.Equal(HttpStatusCode.OK, correcto.StatusCode);
        Assert.Equal("application/pdf", correcto.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Pdf, await correcto.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, otro.StatusCode);
        Assert.Equal("attachment", descarga.Content.Headers.ContentDisposition?.DispositionType);
    }

    [Fact]
    public async Task Firmar_SinAceptarTerminos_Devuelve400()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);

        var respuesta = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/firmar", new { aceptaTerminos = false });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Firmar_EntidadConOtpSinCodigoValido_Devuelve400()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, entidad: entidadConOtp);

        var sinCodigo = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/firmar", new { aceptaTerminos = true });
        var codigoInvalido = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/firmar", new { aceptaTerminos = true, otp = "12ab" });

        Assert.Equal(HttpStatusCode.BadRequest, sinCodigo.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, codigoInvalido.StatusCode);
        Assert.True((await ConsultarAsync(id)).GetProperty("requiereOtp").GetBoolean());
    }

    [Theory]
    [InlineData(CodigosCatalogo.Estados.Rechazado)]
    [InlineData(CodigosCatalogo.Estados.Cancelado)]
    public async Task Firmar_SolicitudRechazadaOAnulada_Devuelve400ConMensaje(string estadoFinal)
    {
        await SembrarCatalogosAsync();
        var (raiz, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, solicitudValida: 1);
        await CrearSolicitudAsync(estadoFinal, idDependiente: raiz);

        var respuesta = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{raiz}/firmar", new { aceptaTerminos = true });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace((await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task Firmar_Vencida_Devuelve400()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, vigencia: FechaEcuador.Ahora.AddMinutes(-5));

        var respuesta = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/firmar", new { aceptaTerminos = true });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Firmar_GuidInexistente_Devuelve404()
    {
        await SembrarCatalogosAsync();
        var respuesta = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{Guid.NewGuid()}/firmar", new { aceptaTerminos = true });
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Rechazar_ValidaMotivo()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);

        var vacio = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/rechazar", new { motivo = "  " });
        var largo = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/rechazar", new { motivo = new string('x', 301) });

        Assert.Equal(HttpStatusCode.BadRequest, vacio.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, largo.StatusCode);
    }

    [Fact]
    public async Task Rechazar_PendienteLaDejaRechazadaYNoSePuedeRepetirNiFirmar()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado);

        var respuesta = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/rechazar", new { motivo = "Datos incorrectos" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Rechazada", (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("estado").GetString());

        var consulta = await ConsultarAsync(id);
        Assert.Equal("Rechazada", consulta.GetProperty("estado").GetString());
        Assert.Equal("Datos incorrectos", consulta.GetProperty("motivoRechazo").GetString());

        var repetido = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/rechazar", new { motivo = "Otra vez" });
        var firmar = await cliente.PostAsJsonAsync($"/api/equisigner/firma-publica/{id}/firmar", new { aceptaTerminos = true });
        Assert.Equal(HttpStatusCode.BadRequest, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, firmar.StatusCode);
    }

    [Fact]
    public async Task ConstruirSolicitudFirma_TomaLosDatosDeLaSolicitudAlmacenadaYSoloEnviaOtpSiLaEntidadLoExige()
    {
        await SembrarCatalogosAsync();
        var (id, _) = await CrearSolicitudAsync(CodigosCatalogo.Estados.Enviado, entidad: entidadConOtp);
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        var contexto = await new ResolverFirmaPublicaManejador().EjecutarAsync(db, id);

        var dto = FirmarFirmaPublicaManejador.ConstruirSolicitudFirma(contexto, new FirmarFirmaPublicaSolicitudDto { AceptaTerminos = true, Otp = "123456" });

        Assert.Equal(id, dto.Guid);
        Assert.Equal(entidadConOtp, dto.Entidad);
        Assert.Equal(1, dto.VerificacionOTP);
        Assert.Equal("123456", dto.OTP);
        Assert.Equal("0912345678", dto.Identificacion);
        Assert.Equal("ana.perez@ejemplo.test", dto.Email);
        Assert.Equal("Ana Pérez", dto.Nombre);
    }

    [Theory]
    [InlineData(null, null, "https://x.test/firmar/")]
    [InlineData("https://credencial.test/p/", "", "https://credencial.test/p/")]
    [InlineData("https://credencial.test/p/", "https://front.test/firmar", "https://front.test/firmar/")]
    [InlineData("https://credencial.test/p/", "  https://front.test/firmar/  ", "https://front.test/firmar/")]
    public void ConstructorUrlFirma_UsaLaBaseConfiguradaOLaDeLaCredencial(string? credencial, string? configurada, string baseEsperada)
    {
        var id = Guid.NewGuid();
        var url = ConstructorUrlFirma.Construir(credencial ?? "https://x.test/firmar/", configurada, id);
        Assert.Equal(baseEsperada + id, url);
    }

    [Fact]
    public void ConstructorUrlFirma_SinBaseConfigurada_ConservaLaConcatenacionSinSeparador()
    {
        var id = Guid.NewGuid();
        Assert.Equal("https://c.test/p?id=" + id, ConstructorUrlFirma.Construir("https://c.test/p?id=", null, id));
    }

    [Theory]
    [InlineData("0912345678", "*******678")]
    [InlineData("12", "**")]
    [InlineData("", "")]
    public void Enmascarar_Identificacion(string valor, string esperado) => Assert.Equal(esperado, Enmascarar.Identificacion(valor));

    [Theory]
    [InlineData("ana@ejemplo.test", "a***@ejemplo.test")]
    [InlineData("sinarroba", "******")]
    public void Enmascarar_Email(string valor, string esperado) => Assert.Equal(esperado, Enmascarar.Email(valor));
}
