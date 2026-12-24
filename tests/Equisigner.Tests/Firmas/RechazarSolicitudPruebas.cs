using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Equisigner.Core.Middleware;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Notificaciones.Correo;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Tests.Firmas;

/// <summary>Contrato de <c>POST /api/equisigner/solicitud/rechazar</c>: respuesta plana con ids Guid y errores HTTP reales.</summary>
public sealed class RechazarSolicitudPruebas
{
    private const string Ruta = "/api/equisigner/solicitud/rechazar";

    private sealed record Escenario(Guid SolicitudId, Guid EntidadId, Guid SubEntidadId, Guid EstadoRechazadoId);

    [Fact]
    public async Task Rechazar_ConEntidadYSubentidad_DevuelveLaSolicitudHijaYLaGuarda()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(e.SolicitudId, e.EntidadId);
        cuerpo["subEntidadId"] = e.SubEntidadId;

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.False(json.TryGetProperty("codigo", out _)); // sin sobre
        var hijaId = json.GetProperty("id").GetGuid();
        Assert.NotEqual(e.SolicitudId, hijaId);
        Assert.Equal(e.SolicitudId, json.GetProperty("solicitudOriginalId").GetGuid());
        Assert.Equal(e.EstadoRechazadoId, json.GetProperty("estadoId").GetGuid());
        Assert.Equal(e.EntidadId, json.GetProperty("entidadId").GetGuid());
        Assert.Equal(e.SubEntidadId, json.GetProperty("subEntidadId").GetGuid());
        Assert.Equal("Prueba rechazo", json.GetProperty("motivoRechazo").GetString());

        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var original = await contexto.Solicitudes.SingleAsync(s => s.Id == e.SolicitudId);
        var hija = await contexto.Solicitudes.SingleAsync(s => s.Id == hijaId);
        Assert.Equal(1, original.SolicitudValida);
        Assert.Equal(e.EntidadId, hija.EntidadId);
        Assert.Equal(e.SubEntidadId, hija.SubEntidadId);
        Assert.Equal(e.SolicitudId, hija.IdDependiente);
        Assert.Equal(0, hija.SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_SinSubentidad_GuardaLaHijaSinSubentidad()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();

        var json = await (await cliente.PostAsJsonAsync(Ruta, CrearCuerpo(e.SolicitudId, e.EntidadId))).Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.TryGetProperty("subEntidadId", out var sub) ? sub.ValueKind == JsonValueKind.Null : true);
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Null((await contexto.Solicitudes.SingleAsync(s => s.Id == json.GetProperty("id").GetGuid())).SubEntidadId);
    }

    [Fact]
    public async Task Rechazar_EntidadQueNoCorrespondeALaSolicitud_Devuelve400YNoModificaNada()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, CrearCuerpo(e.SolicitudId, e.SubEntidadId));
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("no corresponde", json.GetProperty("mensaje").GetString());
        await AssertSolicitudSinCambiosAsync(fabrica);
    }

    [Fact]
    public async Task Rechazar_SubentidadDesconocida_Devuelve400YNoModificaNada()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(e.SolicitudId, e.EntidadId);
        cuerpo["subEntidadId"] = Guid.NewGuid();

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("subentidad", json.GetProperty("mensaje").GetString());
        await AssertSolicitudSinCambiosAsync(fabrica);
    }

    [Fact]
    public async Task Rechazar_SinEntidad_Devuelve400()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(e.SolicitudId, e.EntidadId);
        cuerpo.Remove("entidadId");

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await AssertSolicitudSinCambiosAsync(fabrica);
    }

    [Fact]
    public async Task Rechazar_IdentificadorQueNoEsGuid_Devuelve400()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(e.SolicitudId, e.EntidadId);
        cuerpo["entidadId"] = 15;

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await AssertSolicitudSinCambiosAsync(fabrica);
    }

    [Fact]
    public async Task Rechazar_SolicitudInexistente_Devuelve404()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, CrearCuerpo(Guid.NewGuid(), e.EntidadId));

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Rechazar_DetalleMasivo_RegistraElRechazoEnLaMismaMaestra()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        var (detalleId, siguienteId) = await PrepararDetallesAsync(fabrica, e.SolicitudId, 0);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, CrearCuerpo(detalleId, e.EntidadId));
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(respuesta.StatusCode == HttpStatusCode.OK, json.ToString());
        Assert.Equal(detalleId, json.GetProperty("solicitudOriginalId").GetGuid());
        Assert.Equal(e.EstadoRechazadoId, json.GetProperty("estadoId").GetGuid());

        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var rechazo = await contexto.SolicitudesDetalle.Include(d => d.Estado).SingleAsync(d => d.Id == json.GetProperty("id").GetGuid());
        Assert.Equal(e.SolicitudId, rechazo.SolicitudId);
        Assert.Equal(detalleId, rechazo.IdDependiente);
        Assert.Equal(CodigosCatalogo.Estados.Rechazado, rechazo.Estado.Codigo);
        Assert.Equal(1, rechazo.Orden);
        Assert.Equal("Prueba rechazo", rechazo.MotivoRechazo);
        Assert.Equal(1, (await contexto.SolicitudesDetalle.SingleAsync(d => d.Id == detalleId)).SolicitudValida);
        Assert.Equal(0, (await contexto.SolicitudesDetalle.SingleAsync(d => d.Id == siguienteId)).SolicitudValida);
        Assert.Equal(3, await contexto.SolicitudesDetalle.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_DetalleMasivoYaUtilizado_Devuelve400YNoRegistraElRechazo()
    {
        var fabrica = new FabricaPrueba();
        var e = await PrepararAsync(fabrica);
        var (detalleId, _) = await PrepararDetallesAsync(fabrica, e.SolicitudId, 1);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, CrearCuerpo(detalleId, e.EntidadId));
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("ya no se encuentra habilitado", json.GetProperty("mensaje").GetString());
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(2, await contexto.SolicitudesDetalle.CountAsync());
    }

    private static async Task AssertSolicitudSinCambiosAsync(FabricaPrueba fabrica)
    {
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    private static async Task<(Guid detalleId, Guid siguienteId)> PrepararDetallesAsync(FabricaPrueba fabrica, Guid maestraId, int solicitudValida)
    {
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        SolicitudDetalleEntidad Crear(int orden, int valida)
        {
            var id = Guid.NewGuid();
            return new SolicitudDetalleEntidad { Id = id, IdDependiente = id, SolicitudId = maestraId, Orden = orden, SolicitudValida = valida, Identificacion = "123", Email = "usuario@ejemplo.test" };
        }
        var detalle = Crear(1, solicitudValida);
        var siguiente = Crear(2, 0);
        contexto.SolicitudesDetalle.AddRange(detalle, siguiente);
        await contexto.SaveChangesAsync();
        return (detalle.Id, siguiente.Id);
    }

    private static Dictionary<string, object> CrearCuerpo(Guid solicitudId, Guid entidadId) => new()
    {
        ["solicitudId"] = solicitudId,
        ["entidadId"] = entidadId,
        ["identificacion"] = "123",
        ["email"] = "usuario@ejemplo.test",
        ["celular"] = "123",
        ["motivoRechazo"] = "Prueba rechazo"
    };

    private static async Task<Escenario> PrepararAsync(FabricaPrueba fabrica)
    {
        var solicitudId = Guid.NewGuid();
        var entidadId = Guid.NewGuid();
        var subEntidadId = Guid.NewGuid();
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), CodigoIntegracion = 4, Descripcion = "Aplicacion" };
        contexto.Aplicaciones.Add(aplicacion);
        contexto.EntidadesFirma.AddRange(
            new EntidadFirmaEntidad { Id = entidadId, Codigo = "ENTIDAD_PRUEBA", AplicacionId = aplicacion.Id, Descripcion = "Entidad", MesesVigencia = 11 },
            new EntidadFirmaEntidad { Id = subEntidadId, Codigo = "SUBENTIDAD_PRUEBA", AplicacionId = aplicacion.Id, Descripcion = "Subentidad" });
        var estado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = CodigosCatalogo.Estados.Rechazado, Descripcion = "Rechazado" };
        contexto.Estados.Add(estado);
        contexto.Solicitudes.Add(new SolicitudEntidad
        {
            Id = solicitudId, IdDependiente = solicitudId, EntidadId = entidadId, EstadoId = estado.Id,
            Identificacion = "123", Email = "usuario@ejemplo.test", Celular = "123", SignUuid = "", DocId = "", SolicitudValida = 0
        });
        await contexto.SaveChangesAsync();
        return new Escenario(solicitudId, entidadId, subEntidadId, estado.Id);
    }

    private static async Task<WebApplication> CrearServidorAsync(FabricaPrueba fabrica)
    {
        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseTestServer();
        constructor.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull);
        var credenciales = new CredencialesPrueba();
        var notificacion = new EnviarNotificacionSolicitudManejador(fabrica, credenciales, new CorreoNulo(), NullLogger<EnviarNotificacionSolicitudManejador>.Instance);
        var redireccion = new EnviarRedireccionSolicitudManejador(fabrica, null, NullLogger<EnviarRedireccionSolicitudManejador>.Instance);
        var crm = new EnviarRedireccionCrmManejador(credenciales, null, NullLogger<EnviarRedireccionCrmManejador>.Instance);
        constructor.Services.AddSingleton(new RechazarSolicitudManejador(fabrica, new RechazarSolicitudValidador(), notificacion, redireccion, crm));
        var web = constructor.Build();
        web.UseMiddleware<ManejadorErroresMiddleware>();
        web.MapGroup("/api/equisigner/solicitud").MapRechazarSolicitudPuntoEntrada();
        await web.StartAsync();
        return web;
    }

    private sealed class CorreoNulo : IServicioCorreo
    {
        public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class CredencialesPrueba : ICatalogoCredencialesQueryService
    {
        public Task<CatalogoCredencialEntidad> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default) => Task.FromResult<CatalogoCredencialEntidad>(null);
    }

    private sealed class FabricaPrueba : IFabricaContextoBaseDatos
    {
        private readonly string nombreBase = Guid.NewGuid().ToString();
        public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() => Task.FromResult<BddEquisignerContext>(new ContextoPrueba(nombreBase));
    }

    private sealed class ContextoPrueba(string nombreBase) : BddEquisignerContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase)
            .ConfigureWarnings(advertencias => advertencias.Ignore(InMemoryEventId.TransactionIgnoredWarning));
    }
}
