using System.Net.Http.Json;
using System.Text.Json;
using Equisigner.Features.FirmaMasiva.Envios;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Tests.Infra;

namespace Equisigner.Tests.Integracion;

/// <summary>Búsqueda de solicitudes con filtros y listado paginado de lotes de Firma Masiva.</summary>
public sealed class BusquedaSolicitudesApiPruebas : IDisposable
{
    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    public BusquedaSolicitudesApiPruebas()
    {
        cliente = fabrica.CreateClient();
    }

    private async Task<(Guid EntidadA, Guid EntidadB, Guid EstadoEnviado, Guid EstadoFirmado)> SembrarAsync()
    {
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "App" };
        var entidadA = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Descripcion = "Entidad A" };
        var entidadB = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Descripcion = "Entidad B" };
        var enviado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "ENVIADO", Descripcion = "Enviado" };
        var firmado = new EstadoEntidad { Id = Guid.NewGuid(), Codigo = "FIRMADO", Descripcion = "Firmado" };

        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        db.Aplicaciones.Add(aplicacion);
        db.EntidadesFirma.AddRange(entidadA, entidadB);
        db.Estados.AddRange(enviado, firmado);
        db.Solicitudes.AddRange(
            Solicitud(entidadA.Id, enviado.Id, "0101010101", "ana", new DateTime(2026, 1, 10)),
            Solicitud(entidadA.Id, firmado.Id, "0202020202", "ana", new DateTime(2026, 2, 10)),
            Solicitud(entidadB.Id, enviado.Id, "0303030303", "luis", new DateTime(2026, 3, 10)));
        await db.SaveChangesAsync();
        return (entidadA.Id, entidadB.Id, enviado.Id, firmado.Id);
    }

    private static SolicitudEntidad Solicitud(Guid entidadId, Guid estadoId, string identificacion, string usuario, DateTime fechaIngreso) => new()
    {
        Id = Guid.NewGuid(), IdDependiente = Guid.NewGuid(), EntidadId = entidadId, EstadoId = estadoId,
        Identificacion = identificacion, Usuario = usuario, Email = "persona@ejemplo.test", Celular = "0999999999",
        SignUuid = "", DocId = "", FechaIngreso = fechaIngreso, FechaVigencia = fechaIngreso.AddYears(1)
    };

    private async Task<List<JsonElement>> BuscarAsync(string consulta)
    {
        var json = await cliente.GetFromJsonAsync<JsonElement>("/api/equisigner/solicitud" + consulta);
        return json.EnumerateArray().ToList();
    }

    [Fact]
    public async Task BuscarSolicitudes_SinFiltros_DevuelveTodasOrdenadasPorFechaDescendente()
    {
        await SembrarAsync();

        var resultado = await BuscarAsync(string.Empty);

        Assert.Equal(3, resultado.Count);
        var identificaciones = resultado.Select(r => r.GetProperty("identificacion").GetString()).ToList();
        Assert.Equal(["0303030303", "0202020202", "0101010101"], identificaciones);
    }

    [Fact]
    public async Task BuscarSolicitudes_FiltraPorEntidadEstadoUsuarioEIdentificacion()
    {
        var (entidadA, _, _, estadoFirmado) = await SembrarAsync();

        Assert.Equal(2, (await BuscarAsync($"?entidadId={entidadA}")).Count);

        var firmadasDeA = await BuscarAsync($"?entidadId={entidadA}&estadoId={estadoFirmado}");
        var unica = Assert.Single(firmadasDeA);
        Assert.Equal("0202020202", unica.GetProperty("identificacion").GetString());
        Assert.Equal("Firmado", unica.GetProperty("estadoDescripcion").GetString());

        Assert.Equal(2, (await BuscarAsync("?usuario=ana")).Count);
        Assert.Single(await BuscarAsync("?identificacion=0303030303"));
        Assert.Empty(await BuscarAsync("?identificacion=9999999999"));
    }

    [Fact]
    public async Task BuscarSolicitudes_FiltraPorRangoDeFechaDeIngreso()
    {
        await SembrarAsync();

        var resultado = await BuscarAsync("?fechaIngresoDesde=2026-02-01&fechaIngresoHasta=2026-02-28");

        var unica = Assert.Single(resultado);
        Assert.Equal("0202020202", unica.GetProperty("identificacion").GetString());
    }

    [Fact]
    public async Task ObtenerLotesPaginado_AplicaPaginacionYFiltros()
    {
        var (entidadA, entidadB, _, _) = await SembrarAsync();
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
        {
            for (var i = 1; i <= 5; i++)
            {
                db.LotesFirmaMasiva.Add(new LoteFirmaMasivaEntidad
                {
                    Id = Guid.NewGuid(), EntidadId = i <= 4 ? entidadA : entidadB, Descripcion = $"Lote {i}",
                    NombreArchivoExcel = $"carga{i}.xlsx", RutaEntrada = "in", ClaveIdempotencia = Guid.NewGuid(),
                    Estado = EstadoLoteFirmaMasiva.EnCola, FechaCreacion = new DateTime(2026, 5, i), TotalDocumentos = i
                });
            }
            await db.SaveChangesAsync();
        }

        var pagina1 = await cliente.GetFromJsonAsync<JsonElement>("/api/firma-masiva/envios?pageNumber=1&pageSize=2");
        Assert.Equal(5, pagina1.GetProperty("totalRecords").GetInt32());
        var datos1 = pagina1.GetProperty("data").EnumerateArray().Select(d => d.GetProperty("descripcion").GetString()).ToList();
        Assert.Equal(["Lote 5", "Lote 4"], datos1);

        var pagina3 = await cliente.GetFromJsonAsync<JsonElement>("/api/firma-masiva/envios?pageNumber=3&pageSize=2");
        Assert.Equal(["Lote 1"], pagina3.GetProperty("data").EnumerateArray().Select(d => d.GetProperty("descripcion").GetString()).ToList());

        var filtrado = await cliente.GetFromJsonAsync<JsonElement>($"/api/firma-masiva/envios?entidadId={entidadB}");
        Assert.Equal(1, filtrado.GetProperty("totalRecords").GetInt32());

        var porTexto = await cliente.GetFromJsonAsync<JsonElement>("/api/firma-masiva/envios?texto=carga3");
        Assert.Equal(1, porTexto.GetProperty("totalRecords").GetInt32());
    }
}
