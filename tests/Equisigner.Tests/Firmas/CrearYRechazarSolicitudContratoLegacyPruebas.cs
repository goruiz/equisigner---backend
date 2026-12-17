using System.Data;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Tests.Firmas;
public sealed class CrearSolicitudContratoLegacyPruebas
{
    [Fact]
    public void Mapeo_DevuelveCatalogosNumericosYNulosSinAlterarElResultadoInterno()
    {
        var id = Guid.NewGuid();
        var entidad = new EntidadFirmaEntidad
        {
            Id = Guid.NewGuid(), IdLegacy = 15, Descripcion = "Entidad",
            Aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), IdLegacy = 4, Descripcion = "Aplicacion", Activo = true },
            FechaCreacion = new DateTime(2026, 1, 2), MesesVigencia = 11
        };
        var interno = new CrearSolicitudRespuestaDto
        {
            Id = id, IdDependiente = id, EstadoId = Guid.NewGuid(), EntidadId = entidad.Id,
            Identificacion = "123", SignUuid = "", DocId = "", UrlFirma = "https://ejemplo.test/solicitud"
        };
        var datos = CrearSolicitudRespuestaLegacyDto.Crear(interno, CrearSolicitudEntidadLegacyDto.Crear(entidad, 15, 4), 0);
        var json = JsonSerializer.SerializeToElement(new CrearSolicitudSobreLegacyDto { Codigo = 200, Mensaje = "Éxito", Datos = datos }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var respuesta = json.GetProperty("datos");

        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("tokenFirma").ValueKind);
        Assert.Equal(id.ToString(), respuesta.GetProperty("id").GetString());
        Assert.Equal(1, respuesta.GetProperty("estadoId").GetInt64());
        Assert.Equal(15, respuesta.GetProperty("entidadId").GetInt64());
        Assert.Equal(0, respuesta.GetProperty("subEntidadId").GetInt64());
        Assert.Equal(2, respuesta.GetProperty("tipoId").GetInt64());
        Assert.Equal(JsonValueKind.Null, respuesta.GetProperty("estado").ValueKind);
        Assert.Equal(JsonValueKind.Null, respuesta.GetProperty("usuario").ValueKind);
        var entidadJson = respuesta.GetProperty("entidad");
        Assert.Equal("Entidad", entidadJson.GetProperty("descipcion").GetString());
        Assert.Equal(4, entidadJson.GetProperty("aplicacionId").GetInt64());
        Assert.Equal("Aplicacion", entidadJson.GetProperty("aplicacion").GetProperty("descipcion").GetString());
        Assert.Equal(JsonValueKind.Null, entidadJson.GetProperty("estado").ValueKind);
        Assert.Equal(JsonValueKind.Null, entidadJson.GetProperty("tramaSubidaGestorDocumental").ValueKind);
        Assert.Equal(entidad.Id, interno.EntidadId);
    }

    [Fact]
    public async Task Endpoint_EntidadSinIdLegacy_DevuelveErrorSinEjecutarCreacion()
    {
        var fabrica = new FabricaEquisignerPrueba();
        var idEntidad = Guid.NewGuid();
        await using (var contexto = await fabrica.CrearDbContextEquisignerAsync())
        {
            var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), IdLegacy = 4, Descripcion = "Aplicacion" };
            contexto.Aplicaciones.Add(aplicacion);
            contexto.EntidadesFirma.Add(new EntidadFirmaEntidad { Id = idEntidad, AplicacionId = aplicacion.Id, Descripcion = "Entidad" });
            await contexto.SaveChangesAsync();
        }

        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseTestServer();
        constructor.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull);
        constructor.Services.AddSingleton<IFabricaContextoBaseDatos>(fabrica);
        constructor.Services.AddSingleton(new CrearSolicitudManejador(null, null, null, null, null, null, null, null, null, null, null));
        await using var aplicacionWeb = constructor.Build();
        aplicacionWeb.MapGroup("/api/equisigner/solicitud").MapCrearSolicitudPuntoEntrada();
        await aplicacionWeb.StartAsync();
        using var cliente = aplicacionWeb.GetTestClient();
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/", new
        {
            entidadGuid = idEntidad, identificacion = "123", celular = "123", email = "usuario@ejemplo.test"
        });
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("datos").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("tokenFirma").ValueKind);
        Assert.Contains("identificador legacy", json.GetProperty("mensaje").GetString());
    }

    private sealed class FabricaEquisignerPrueba : IFabricaContextoBaseDatos
    {
        private readonly string nombreBase = Guid.NewGuid().ToString();
        public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() => Task.FromResult<BddEquisignerContext>(new ContextoPrueba(nombreBase));
        public Task<IDbConnection> CrearConexionSqlAsync() => throw new InvalidOperationException();
    }

    private sealed class ContextoPrueba(string nombreBase) : BddEquisignerContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase);
    }
}
public sealed class RechazarSolicitudContratoLegacyPruebas
{
    [Theory]
    [InlineData("entidad")]
    [InlineData("entidadId")]
    [InlineData("entidadGuid")]
    public async Task Rechazar_IdentificadorCompatible_DevuelveSobreYGuardaSolicitudHija(string campo)
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, entidadId, subEntidadId) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(solicitudId);
        cuerpo[campo] = campo == "entidadGuid" ? entidadId : 15L;
        cuerpo["subEntidadId"] = 16;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        Assert.Equal("Éxito", json.GetProperty("mensaje").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("tokenFirma").ValueKind);
        var datos = json.GetProperty("datos");
        var hijaId = datos.GetProperty("id").GetGuid();
        Assert.NotEqual(solicitudId, hijaId);
        Assert.Equal(solicitudId, datos.GetProperty("idDependiente").GetGuid());
        Assert.Equal(5, datos.GetProperty("estadoId").GetInt64());
        Assert.Equal(15, datos.GetProperty("entidadId").GetInt64());
        Assert.Equal(16, datos.GetProperty("subEntidadId").GetInt64());
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("tipoId").ValueKind);
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("estado").ValueKind);
        Assert.Equal("Prueba rechazo", datos.GetProperty("motivoRechazo").GetString());
        Assert.Equal("Entidad", datos.GetProperty("entidad").GetProperty("descipcion").GetString());
        Assert.Equal(4, datos.GetProperty("entidad").GetProperty("aplicacion").GetProperty("id").GetInt64());

        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var original = await contexto.Solicitudes.SingleAsync(s => s.Id == solicitudId);
        var hija = await contexto.Solicitudes.SingleAsync(s => s.Id == hijaId);
        Assert.Equal(1, original.SolicitudValida);
        Assert.Equal(entidadId, hija.EntidadId);
        Assert.Equal(subEntidadId, hija.SubEntidadId);
        Assert.Equal(solicitudId, hija.IdDependiente);
        Assert.Equal(0, hija.SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_IdentificadoresCoincidentesYSubentidadCero_DevuelveDatosLegacy()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, entidadId, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(solicitudId);
        cuerpo["entidad"] = 15;
        cuerpo["entidadId"] = 15;
        cuerpo["entidadGuid"] = entidadId;
        cuerpo["subEntidadId"] = 0;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(200, json.GetProperty("codigo").GetInt32());
        var datos = json.GetProperty("datos");
        Assert.Equal(0, datos.GetProperty("subEntidadId").GetInt64());
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("subEntidad").ValueKind);
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("entidad").GetProperty("estado").ValueKind);
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var hija = await contexto.Solicitudes.SingleAsync(s => s.Id == datos.GetProperty("id").GetGuid());
        Assert.Null(hija.SubEntidadId);
    }

    [Fact]
    public async Task Rechazar_SinIdentificador_DejaSolicitudSinCambios()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, _, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", CrearCuerpo(solicitudId));
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Contains("Debe proporcionar Entidad", json.GetProperty("mensaje").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("datos").ValueKind);
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_IdentificadoresContradictorios_NoModificaSolicitud()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, entidadId, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(solicitudId);
        cuerpo["entidad"] = 15;
        cuerpo["entidadId"] = 99;
        cuerpo["entidadGuid"] = entidadId;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("datos").ValueKind);
        Assert.Contains("no corresponde", json.GetProperty("mensaje").GetString());
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_GuidEnCampoNumerico_Devuelve400SinModificarSolicitud()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, entidadId, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(solicitudId);
        cuerpo["entidad"] = entidadId.ToString();
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_SubentidadDesconocida_NoModificaSolicitud()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (solicitudId, _, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(solicitudId);
        cuerpo["entidad"] = 15;
        cuerpo["subEntidadId"] = 999;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Contains("subentidad", json.GetProperty("mensaje").GetString());
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_DetalleMasivo_RegistraElRechazoEnLaMismaMaestra()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (maestraId, entidadId, _) = await PrepararAsync(fabrica);
        var (detalleId, siguienteId) = await PrepararDetallesAsync(fabrica, maestraId, 0);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(detalleId);
        cuerpo["entidadGuid"] = entidadId;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("codigo").GetInt32() == 200, json.ToString());
        var datos = json.GetProperty("datos");
        Assert.Equal(detalleId, datos.GetProperty("idDependiente").GetGuid());
        Assert.Equal(5, datos.GetProperty("estadoId").GetInt64());

        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var rechazo = await contexto.SolicitudesDetalle.Include(d => d.Estado).SingleAsync(d => d.Id == datos.GetProperty("id").GetGuid());
        Assert.Equal(maestraId, rechazo.SolicitudId);
        Assert.Equal(detalleId, rechazo.IdDependiente);
        Assert.Equal(5, rechazo.Estado.IdLegacy);
        Assert.Equal(1, rechazo.Orden);
        Assert.Equal("Prueba rechazo", rechazo.MotivoRechazo);
        Assert.Equal(1, (await contexto.SolicitudesDetalle.SingleAsync(d => d.Id == detalleId)).SolicitudValida);
        Assert.Equal(0, (await contexto.SolicitudesDetalle.SingleAsync(d => d.Id == siguienteId)).SolicitudValida);
        Assert.Equal(3, await contexto.SolicitudesDetalle.CountAsync());
        Assert.Equal(0, (await contexto.Solicitudes.SingleAsync()).SolicitudValida);
    }

    [Fact]
    public async Task Rechazar_DetalleMasivoYaUtilizado_NoRegistraElRechazo()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (maestraId, entidadId, _) = await PrepararAsync(fabrica);
        var (detalleId, _) = await PrepararDetallesAsync(fabrica, maestraId, 1);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(detalleId);
        cuerpo["entidadGuid"] = entidadId;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
        Assert.Contains("ya no se encuentra habilitado", json.GetProperty("mensaje").GetString());
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        Assert.Equal(2, await contexto.SolicitudesDetalle.CountAsync());
    }

    [Fact]
    public async Task Rechazar_GuidInexistente_DevuelveCodigo500()
    {
        var fabrica = new FabricaRechazoPrueba();
        var (_, entidadId, _) = await PrepararAsync(fabrica);
        await using var web = await CrearServidorAsync(fabrica);
        using var cliente = web.GetTestClient();
        var cuerpo = CrearCuerpo(Guid.NewGuid());
        cuerpo["entidadGuid"] = entidadId;
        using var respuesta = await cliente.PostAsJsonAsync("/api/equisigner/solicitud/rechazar", cuerpo);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(500, json.GetProperty("codigo").GetInt32());
    }

    private static async Task<(Guid detalleId, Guid siguienteId)> PrepararDetallesAsync(FabricaRechazoPrueba fabrica, Guid maestraId, int solicitudValida)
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

    private static Dictionary<string, object> CrearCuerpo(Guid solicitudId) => new()
    {
        ["guid"] = solicitudId,
        ["identificacion"] = "123",
        ["email"] = "usuario@ejemplo.test",
        ["celular"] = "123",
        ["motivoRechazo"] = "Prueba rechazo"
    };

    private static async Task<(Guid solicitudId, Guid entidadId, Guid subEntidadId)> PrepararAsync(FabricaRechazoPrueba fabrica)
    {
        var solicitudId = Guid.NewGuid();
        var entidadId = Guid.NewGuid();
        var subEntidadId = Guid.NewGuid();
        await using var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), IdLegacy = 4, Descripcion = "Aplicacion" };
        contexto.Aplicaciones.Add(aplicacion);
        contexto.EntidadesFirma.AddRange(
            new EntidadFirmaEntidad { Id = entidadId, IdLegacy = 15, AplicacionId = aplicacion.Id, Descripcion = "Entidad", MesesVigencia = 11 },
            new EntidadFirmaEntidad { Id = subEntidadId, IdLegacy = 16, AplicacionId = aplicacion.Id, Descripcion = "Subentidad" });
        var estado = new EstadoEntidad { Id = Guid.NewGuid(), IdLegacy = 5, Descripcion = "Rechazado" };
        contexto.Estados.Add(estado);
        contexto.Solicitudes.Add(new SolicitudEntidad
        {
            Id = solicitudId, IdDependiente = solicitudId, EntidadId = entidadId, EstadoId = estado.Id,
            Identificacion = "123", Email = "usuario@ejemplo.test", Celular = "123", SignUuid = "", DocId = "", SolicitudValida = 0
        });
        await contexto.SaveChangesAsync();
        return (solicitudId, entidadId, subEntidadId);
    }

    private static async Task<WebApplication> CrearServidorAsync(FabricaRechazoPrueba fabrica)
    {
        var constructor = WebApplication.CreateBuilder();
        constructor.WebHost.UseTestServer();
        constructor.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull);
        var credenciales = new CredencialesPrueba();
        var notificacion = new EnviarNotificacionSolicitudManejador(fabrica, credenciales, NullLogger<EnviarNotificacionSolicitudManejador>.Instance);
        var redireccion = new EnviarRedireccionSolicitudManejador(fabrica, null, NullLogger<EnviarRedireccionSolicitudManejador>.Instance);
        var crm = new EnviarRedireccionCrmManejador(credenciales, null, NullLogger<EnviarRedireccionCrmManejador>.Instance);
        constructor.Services.AddSingleton(new RechazarSolicitudManejador(fabrica, new RechazarSolicitudValidador(), notificacion, redireccion, crm));
        var web = constructor.Build();
        web.MapGroup("/api/equisigner/solicitud").MapRechazarSolicitudPuntoEntrada();
        await web.StartAsync();
        return web;
    }

    private sealed class CredencialesPrueba : ICatalogoCredencialesQueryService
    {
        public Task<CatalogoCredencialEntidad> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default) => Task.FromResult<CatalogoCredencialEntidad>(null);
    }

    private sealed class FabricaRechazoPrueba : IFabricaContextoBaseDatos
    {
        private readonly string nombreBase = Guid.NewGuid().ToString();
        public Task<BddEquisignerContext> CrearDbContextEquisignerAsync() => Task.FromResult<BddEquisignerContext>(new ContextoRechazoPrueba(nombreBase));
        public Task<IDbConnection> CrearConexionSqlAsync() => throw new InvalidOperationException();
    }

    private sealed class ContextoRechazoPrueba(string nombreBase) : BddEquisignerContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones.UseInMemoryDatabase(nombreBase)
            .ConfigureWarnings(advertencias => advertencias.Ignore(InMemoryEventId.TransactionIgnoredWarning));
    }
}
