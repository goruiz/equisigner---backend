using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Firmas;

/// <summary>Contrato de <c>POST /api/equisigner/solicitud</c>: sin sobre, ids Guid y errores con su código HTTP real.</summary>
public sealed class CrearSolicitudPruebas : IDisposable
{
    private const string Ruta = "/api/equisigner/solicitud";

    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;

    public CrearSolicitudPruebas() => cliente = fabrica.CreateClient();

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    private static object Cuerpo(Guid entidadId) => new
    {
        entidadId,
        identificacion = "0912345678",
        email = "usuario@ejemplo.test",
        celular = "0991234567",
        archivo = new[] { Convert.ToBase64String(SembradoDesarrollo.PdfMinimo("contrato")) }
    };

    [Fact]
    public async Task Crear_EntidadInexistente_Devuelve404ConMensaje_NoUn200ConCodigo500()
    {
        using var respuesta = await cliente.PostAsJsonAsync(Ruta, Cuerpo(Guid.NewGuid()));
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("entidad", json.GetProperty("mensaje").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.False(json.TryGetProperty("codigo", out _));
    }

    [Fact]
    public async Task Crear_SinArchivos_Devuelve400ConLosErroresDeValidacion()
    {
        using var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            entidadId = Guid.NewGuid(), identificacion = "0912345678", email = "usuario@ejemplo.test", celular = "0991234567"
        });
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.True(json.GetProperty("errores").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Crear_EntidadComoNumero_Devuelve400()
    {
        using var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            entidadId = 15, identificacion = "0912345678", email = "usuario@ejemplo.test", celular = "0991234567",
            archivo = new[] { Convert.ToBase64String(SembradoDesarrollo.PdfMinimo("contrato")) }
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public void Respuesta_Desde_ProyectaLaSolicitudConIdsGuid()
    {
        var solicitud = new SolicitudEntidad
        {
            Id = Guid.NewGuid(), IdDependiente = Guid.NewGuid(), EstadoId = Guid.NewGuid(), EntidadId = Guid.NewGuid(), SubEntidadId = Guid.NewGuid(),
            TipoId = Guid.NewGuid(), Identificacion = "123", Email = "a@b.test", Celular = "1", SignUuid = "", DocId = "",
            UrlFirma = "https://ejemplo.test/firmar/1", FechaIngreso = new DateTime(2026, 1, 1), FechaVigencia = new DateTime(2026, 2, 1)
        };

        var respuesta = CrearSolicitudRespuestaDto.Desde(solicitud);

        Assert.Equal(solicitud.Id, respuesta.Id);
        Assert.Equal(solicitud.EstadoId, respuesta.EstadoId);
        Assert.Equal(solicitud.EntidadId, respuesta.EntidadId);
        Assert.Equal(solicitud.SubEntidadId, respuesta.SubEntidadId);
        Assert.Equal(solicitud.TipoId, respuesta.TipoId);
        Assert.Equal(solicitud.UrlFirma, respuesta.UrlFirma);
        Assert.Equal(solicitud.FechaVigencia, respuesta.FechaVigencia);
    }
}
