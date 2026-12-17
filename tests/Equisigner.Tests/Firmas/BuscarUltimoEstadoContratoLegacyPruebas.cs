using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Infrastructure.AlmacenDocumentos;

namespace Equisigner.Tests.Firmas;
public sealed class BuscarUltimoEstadoContratoLegacyPruebas
{
    [Fact]
    public async Task UltimoEstado_ConDatos_ExponeContratoYDocumentosDisponibles()
    {
        var fabrica = new FabricaPruebaEquisigner();
        var solicitudId = Guid.NewGuid();
        var clienteId = Guid.NewGuid();
        var archivo = new byte[] { 37, 80, 68, 70, 45, 49 };
        await PrepararAsync(fabrica, solicitudId, clienteId, archivo, 4);
        await using var web = await CrearServidorAsync(fabrica);
        using var clienteHttp = web.GetTestClient();
        using var respuesta = await clienteHttp.GetAsync("/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidad=15");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        Assert.Equal("Éxito", json.GetProperty("mensaje").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("tokenFirma").ValueKind);
        var datos = json.GetProperty("datos");
        Assert.Equal(solicitudId, datos.GetProperty("solicitudId").GetGuid());
        Assert.Equal(Convert.ToBase64String(archivo), datos.GetProperty("documentos")[0].GetString());
        Assert.True(datos.GetProperty("documentoValidacion").GetBoolean());
        var solicitud = datos.GetProperty("solicitud");
        Assert.Equal(solicitudId, solicitud.GetProperty("idDependiente").GetGuid());
        Assert.Equal(6, solicitud.GetProperty("estadoId").GetInt64());
        Assert.Equal(15, solicitud.GetProperty("entidadId").GetInt64());
        Assert.Equal(0, solicitud.GetProperty("subEntidadId").GetInt64());
        Assert.Equal(JsonValueKind.Null, solicitud.GetProperty("subEntidad").ValueKind);
        Assert.Equal(JsonValueKind.Null, solicitud.GetProperty("tipoId").ValueKind);
        Assert.Equal(JsonValueKind.Null, solicitud.GetProperty("tipo").ValueKind);
        var estado = solicitud.GetProperty("estado");
        Assert.Equal("Firmado", estado.GetProperty("descipcion").GetString());
        Assert.False(estado.GetProperty("estado").GetBoolean());
        Assert.Equal(new DateTime(2020, 1, 2), estado.GetProperty("fecha").GetDateTime());
        var entidad = solicitud.GetProperty("entidad");
        Assert.Equal(4, entidad.GetProperty("aplicacionId").GetInt64());
        Assert.Equal(JsonValueKind.Null, entidad.GetProperty("aplicacion").ValueKind);
        Assert.Equal(JsonValueKind.Null, entidad.GetProperty("estado").ValueKind);
        Assert.Equal(new DateTime(2025, 2, 3), entidad.GetProperty("fecha").GetDateTime());
        Assert.Equal(JsonValueKind.Null, entidad.GetProperty("textoRecordatorio").ValueKind);
        var cliente = datos.GetProperty("cliente");
        Assert.Equal(clienteId, cliente.GetProperty("id").GetGuid());
        Assert.Equal("Nombre", cliente.GetProperty("nombres").GetString());
        Assert.Equal(JsonValueKind.Null, cliente.GetProperty("estado").ValueKind);
        Assert.Equal(new DateTime(2025, 3, 4), cliente.GetProperty("fecha").GetDateTime());
    }

    [Fact]
    public async Task UltimoEstado_SinSolicitud_DevuelveDatosYTokenNulos()
    {
        var fabrica = new FabricaPruebaEquisigner();
        await using var web = await CrearServidorAsync(fabrica);
        using var clienteHttp = web.GetTestClient();
        using var respuesta = await clienteHttp.GetAsync("/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidad=15");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Equal("No se encontraron datos con el código de solicitud", json.GetProperty("mensaje").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("datos").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("tokenFirma").ValueKind);
    }

    [Fact]
    public async Task UltimoEstado_AplicacionSinIdLegacy_NoInventaIdentificador()
    {
        var fabrica = new FabricaPruebaEquisigner();
        await PrepararAsync(fabrica, Guid.NewGuid(), Guid.NewGuid(), new byte[] { 37, 80, 68, 70 }, null);
        await using var web = await CrearServidorAsync(fabrica);
        using var clienteHttp = web.GetTestClient();
        using var respuesta = await clienteHttp.GetAsync("/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidad=15");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("datos").GetProperty("solicitud").GetProperty("entidad").GetProperty("aplicacionId").ValueKind);
    }

    [Fact]
    public async Task UltimoEstado_SinContenido_ConservaListaVaciaYValidacionFalsa()
    {
        var fabrica = new FabricaPruebaEquisigner();
        await PrepararAsync(fabrica, Guid.NewGuid(), Guid.NewGuid(), new byte[] { 37, 80, 68, 70 }, 4);
        await using (var contexto = await fabrica.CrearDbContextEquisignerAsync())
        {
            var documento = await contexto.Documentos.SingleAsync();
            documento.Base64 = null;
            await contexto.SaveChangesAsync();
        }
        await using var web = await CrearServidorAsync(fabrica);
        using var clienteHttp = web.GetTestClient();
        using var respuesta = await clienteHttp.GetAsync("/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidad=15");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        var datos = json.GetProperty("datos");
        Assert.Equal(0, datos.GetProperty("documentos").GetArrayLength());
        Assert.False(datos.GetProperty("documentoValidacion").GetBoolean());
    }

    [Fact]
    public async Task UltimoEstadoPorGuid_ConservaContratoAnterior()
    {
        var fabrica = new FabricaPruebaEquisigner();
        var solicitudId = Guid.NewGuid();
        await PrepararAsync(fabrica, solicitudId, Guid.NewGuid(), new byte[] { 37, 80, 68, 70 }, 4);
        await using var web = await CrearServidorAsync(fabrica);
        using var clienteHttp = web.GetTestClient();
        using var respuesta = await clienteHttp.GetAsync($"/api/equisigner/solicitud/ultimo-estado/{solicitudId}");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        Assert.False(json.TryGetProperty("tokenFirma", out _));
        var datos = json.GetProperty("datos");
        Assert.False(datos.GetProperty("cliente").TryGetProperty("fechaCreacion", out _));
        var estado = datos.GetProperty("solicitud").GetProperty("estado");
        Assert.Equal("Firmado", estado.GetProperty("descipcion").GetString());
        Assert.False(estado.TryGetProperty("fecha", out _));
    }

    private static async Task PrepararAsync(FabricaPruebaEquisigner fabrica, Guid solicitudId, Guid clienteId, byte[] archivo, long? aplicacionIdLegacy)
    {
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), IdLegacy = aplicacionIdLegacy, Descripcion = "Aplicacion" };
        var entidad = new EntidadFirmaEntidad { Id = Guid.NewGuid(), IdLegacy = 15, AplicacionId = aplicacion.Id, Descripcion = "Entidad", FechaCreacion = new DateTime(2025, 2, 3) };
        var estado = new EstadoEntidad { Id = Guid.NewGuid(), IdLegacy = 6, Descripcion = "Firmado", Activo = false, FechaCreacion = new DateTime(2020, 1, 2) };
        contexto.Aplicaciones.Add(aplicacion);
        contexto.EntidadesFirma.Add(entidad);
        contexto.Estados.Add(estado);
        contexto.Clientes.Add(new ClienteEntidad { Id = clienteId, Identificacion = "1234567890", Nombres = "Nombre", FechaCreacion = new DateTime(2025, 3, 4) });
        contexto.Solicitudes.Add(new SolicitudEntidad
        {
            Id = solicitudId, IdDependiente = solicitudId, EstadoId = estado.Id, EntidadId = entidad.Id,
            Identificacion = "1234567890", Email = "usuario@ejemplo.test", Celular = "123", SignUuid = "", DocId = "", FechaVigencia = new DateTime(2028, 1, 1)
        });
        contexto.Documentos.Add(new DocumentoEntidad
        {
            Id = Guid.NewGuid(), SolicitudId = solicitudId, Nombre = "documento", Extension = ".pdf", Tipo = "application/pdf", Base64 = archivo
        });
        await contexto.SaveChangesAsync();
    }

    private static async Task<WebApplication> CrearServidorAsync(FabricaPruebaEquisigner fabrica)
    {
        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseTestServer();
        constructor.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
        constructor.Services.AddSingleton(new BuscarUltimoEstadoSolicitudManejador(fabrica, new AlmacenPrueba()));
        constructor.Services.AddSingleton(new BuscarUltimoEstadoGuidSolicitudManejador(fabrica, new AlmacenPrueba()));
        var web = constructor.Build();
        var grupo = web.MapGroup("/api/equisigner/solicitud");
        grupo.MapBuscarUltimoEstadoSolicitudPuntoEntrada();
        grupo.MapBuscarUltimoEstadoGuidSolicitudPuntoEntrada();
        await web.StartAsync();
        return web;
    }

    private sealed class FabricaPruebaEquisigner : IFabricaContextoBaseDatos
    {
        private readonly string nombreBase = Guid.NewGuid().ToString();
        public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() => Task.FromResult<BddEquisignerContext>(new ContextoPrueba(nombreBase));
        public Task<IDbConnection> CrearConexionSqlAsync() => throw new InvalidOperationException();
    }

    private sealed class ContextoPrueba(string nombreBase) : BddEquisignerContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase);
    }

    private sealed class AlmacenPrueba : IAlmacenDocumentos
    {
        public Task<ResultadoAlmacenDocumento> GuardarAsync(Guid solicitudId, Guid documentoId, string extension, byte[] contenido, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
}
