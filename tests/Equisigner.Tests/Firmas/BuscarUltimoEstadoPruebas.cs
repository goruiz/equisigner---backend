using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Equisigner.Core.Middleware;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Tests.Firmas;

/// <summary>Contrato de las búsquedas de último estado: respuesta plana con ids Guid y errores HTTP reales.</summary>
public sealed class BuscarUltimoEstadoPruebas
{
    private static readonly Guid EntidadId = Guid.NewGuid();

    [Fact]
    public async Task UltimoEstado_ConDatos_ExponeSolicitudClienteYDocumentos()
    {
        var fabrica = new FabricaPrueba();
        var almacen = new AlmacenMemoria();
        var solicitudId = Guid.NewGuid();
        var clienteId = Guid.NewGuid();
        var archivo = new byte[] { 37, 80, 68, 70, 45, 49 };
        await PrepararAsync(fabrica, almacen, solicitudId, clienteId, archivo);
        await using var web = await CrearServidorAsync(fabrica, almacen);
        using var http = web.GetTestClient();

        using var respuesta = await http.GetAsync($"/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidadId={EntidadId}");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.False(json.TryGetProperty("codigo", out _)); // sin sobre
        Assert.Equal(Convert.ToBase64String(archivo), json.GetProperty("documentos")[0].GetString());
        Assert.True(json.GetProperty("documentoValidacion").GetBoolean());

        var solicitud = json.GetProperty("solicitud");
        Assert.Equal(solicitudId, solicitud.GetProperty("id").GetGuid());
        Assert.Equal(EntidadId, solicitud.GetProperty("entidadId").GetGuid());
        Assert.Equal(solicitud.GetProperty("estadoId").GetGuid(), solicitud.GetProperty("estado").GetProperty("id").GetGuid());
        Assert.Equal("FIRMADO", solicitud.GetProperty("estado").GetProperty("codigo").GetString());
        Assert.Equal("Firmado", solicitud.GetProperty("estado").GetProperty("descripcion").GetString());
        Assert.Equal("Entidad", solicitud.GetProperty("entidad").GetProperty("descripcion").GetString());

        var cliente = json.GetProperty("cliente");
        Assert.Equal(clienteId, cliente.GetProperty("id").GetGuid());
        Assert.Equal("Nombre", cliente.GetProperty("nombres").GetString());
    }

    [Fact]
    public async Task UltimoEstado_SinSolicitud_Devuelve404ConMensaje()
    {
        var fabrica = new FabricaPrueba();
        await using var web = await CrearServidorAsync(fabrica, new AlmacenMemoria());
        using var http = web.GetTestClient();

        using var respuesta = await http.GetAsync($"/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidadId={EntidadId}");
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task UltimoEstado_ConIdentificacionConSufijo001_EncuentraLaSolicitud()
    {
        var fabrica = new FabricaPrueba();
        var almacen = new AlmacenMemoria();
        await PrepararAsync(fabrica, almacen, Guid.NewGuid(), Guid.NewGuid(), [37, 80, 68, 70]);
        await using var web = await CrearServidorAsync(fabrica, almacen);
        using var http = web.GetTestClient();

        using var respuesta = await http.GetAsync($"/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890001&entidadId={EntidadId}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task UltimoEstado_SinContenidoEnElAlmacen_ConservaListaVaciaYValidacionFalsa()
    {
        var fabrica = new FabricaPrueba();
        var almacen = new AlmacenMemoria();
        await PrepararAsync(fabrica, almacen, Guid.NewGuid(), Guid.NewGuid(), [37, 80, 68, 70]);
        await using (var contexto = await fabrica.CrearDbContextEquisignerAsync())
        {
            var documento = await contexto.Documentos.SingleAsync();
            documento.RutaArchivo = null;
            await contexto.SaveChangesAsync();
        }
        await using var web = await CrearServidorAsync(fabrica, almacen);
        using var http = web.GetTestClient();

        var json = await http.GetFromJsonAsync<JsonElement>($"/api/equisigner/solicitud/ultimo-estado?identificacion=1234567890&entidadId={EntidadId}");

        Assert.Equal(0, json.GetProperty("documentos").GetArrayLength());
        Assert.False(json.GetProperty("documentoValidacion").GetBoolean());
    }

    [Fact]
    public async Task UltimoEstadoPorGuid_DevuelveLaMismaForma_Y404SiNoExiste()
    {
        var fabrica = new FabricaPrueba();
        var almacen = new AlmacenMemoria();
        var solicitudId = Guid.NewGuid();
        await PrepararAsync(fabrica, almacen, solicitudId, Guid.NewGuid(), [37, 80, 68, 70]);
        await using var web = await CrearServidorAsync(fabrica, almacen);
        using var http = web.GetTestClient();

        var json = await http.GetFromJsonAsync<JsonElement>($"/api/equisigner/solicitud/ultimo-estado/{solicitudId}");
        Assert.Equal(solicitudId, json.GetProperty("solicitud").GetProperty("id").GetGuid());
        Assert.Equal("Firmado", json.GetProperty("solicitud").GetProperty("estado").GetProperty("descripcion").GetString());

        using var inexistente = await http.GetAsync($"/api/equisigner/solicitud/ultimo-estado/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    private static async Task PrepararAsync(FabricaPrueba fabrica, AlmacenMemoria almacen, Guid solicitudId, Guid clienteId, byte[] archivo)
    {
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "Aplicacion" };
        var entidad = new EntidadFirmaEntidad { Id = EntidadId, AplicacionId = aplicacion.Id, Descripcion = "Entidad", FechaCreacion = new DateTime(2025, 2, 3) };
        var estado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "FIRMADO", Descripcion = "Firmado", FechaCreacion = new DateTime(2020, 1, 2) };
        var documento = new DocumentoEntidad { Id = Guid.NewGuid(), SolicitudId = solicitudId, Nombre = "documento", Extension = ".pdf", Tipo = "application/pdf" };
        await documento.GuardarContenidoAsync(almacen, solicitudId, archivo);
        contexto.Aplicaciones.Add(aplicacion);
        contexto.EntidadesFirma.Add(entidad);
        contexto.Estados.Add(estado);
        contexto.Clientes.Add(new ClienteEntidad { Id = clienteId, Identificacion = "1234567890", Nombres = "Nombre", FechaCreacion = new DateTime(2025, 3, 4) });
        contexto.Solicitudes.Add(new SolicitudEntidad
        {
            Id = solicitudId, IdDependiente = solicitudId, EstadoId = estado.Id, EntidadId = entidad.Id,
            Identificacion = "1234567890", Email = "usuario@ejemplo.test", Celular = "123", SignUuid = "", DocId = "", FechaVigencia = new DateTime(2028, 1, 1)
        });
        contexto.Documentos.Add(documento);
        await contexto.SaveChangesAsync();
    }

    private static async Task<WebApplication> CrearServidorAsync(FabricaPrueba fabrica, AlmacenMemoria almacen)
    {
        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseTestServer();
        constructor.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
        constructor.Services.AddSingleton(new BuscarUltimoEstadoSolicitudManejador(fabrica, almacen));
        constructor.Services.AddSingleton(new BuscarUltimoEstadoGuidSolicitudManejador(fabrica, almacen));
        var web = constructor.Build();
        web.UseMiddleware<ManejadorErroresMiddleware>();
        var grupo = web.MapGroup("/api/equisigner/solicitud");
        grupo.MapBuscarUltimoEstadoSolicitudPuntoEntrada();
        grupo.MapBuscarUltimoEstadoGuidSolicitudPuntoEntrada();
        await web.StartAsync();
        return web;
    }

    private sealed class FabricaPrueba : IFabricaContextoBaseDatos
    {
        private readonly string nombreBase = Guid.NewGuid().ToString();
        public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() => Task.FromResult<BddEquisignerContext>(new ContextoPrueba(nombreBase));
    }

    private sealed class ContextoPrueba(string nombreBase) : BddEquisignerContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase);
    }

    /// <summary>Almacén de documentos en memoria: evita tocar el disco.</summary>
    private sealed class AlmacenMemoria : IAlmacenDocumentos
    {
        private readonly Dictionary<string, byte[]> archivos = [];

        public Task<ResultadoAlmacenDocumento> GuardarAsync(Guid solicitudId, Guid documentoId, string extension, byte[] contenido, CancellationToken cancellationToken = default)
        {
            var ruta = $"{solicitudId}/{documentoId}{extension}";
            archivos[ruta] = contenido;
            return Task.FromResult(new ResultadoAlmacenDocumento(ruta, contenido.Length, "hash"));
        }

        public Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default) => Task.FromResult(archivos[rutaRelativa]);

        public Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default)
        {
            archivos.Remove(rutaRelativa);
            return Task.CompletedTask;
        }
    }
}
