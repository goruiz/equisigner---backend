using Equisigner.Tests.Infra;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Equisigner.Tests.Gestion;

/// <summary>
/// Verifica que cada endpoint listado en la tabla de resumen de <c>CONTRATO_API.md</c> del frontend existe en el backend con el
/// mismo verbo y ruta (bajo <c>/Gestion</c>, sin <c>/api</c>), y que la fachada no expone rutas fuera del contrato.
/// </summary>
public sealed class ContratoGestionPruebas : IDisposable
{
    /// <summary>Lista embebida: método y ruta relativa de los 25 endpoints del contrato (sección 2 del documento).</summary>
    public static readonly (string Metodo, string Ruta)[] EndpointsContrato =
    [
        ("POST", "Solicitud/GetByFilters"),
        ("GET", "Solicitud/Buscar/Unico/Guid"),
        ("GET", "Estado/Buscar"),
        ("GET", "Entidad/Buscar"),
        ("GET", "Documento/Descargar"),
        ("GET", "UsuarioEntidad/ObtenerPermisosByEmail"),
        ("POST", "UsuarioEntidad/GetByFilters"),
        ("GET", "UsuarioEntidad/GetById"),
        ("POST", "UsuarioEntidad/Crear"),
        ("PUT", "UsuarioEntidad/Actualizar"),
        ("DELETE", "UsuarioEntidad/Eliminar"),
        ("GET", "UsuarioEntidad/PermisosVisualizacion"),
        ("GET", "UsuarioEntidad/BuscarPorGrupo"),
        ("GET", "UsuarioEntidad/BuscarNoAsignadosPorGrupo"),
        ("POST", "Grupo/GetByFilters"),
        ("GET", "Grupo/GetById"),
        ("POST", "Grupo/Crear"),
        ("PUT", "Grupo/Actualizar"),
        ("DELETE", "Grupo/Eliminar"),
        ("POST", "Grupo/AgregarEntidad"),
        ("DELETE", "Grupo/QuitarEntidad"),
        ("POST", "Grupo/AgregarUsuario"),
        ("DELETE", "Grupo/QuitarUsuario"),
        ("GET", "Entidad/BuscarPorGrupo"),
        ("GET", "Entidad/BuscarNoAsignadasPorGrupo")
    ];

    private readonly EquisignerApiFactory fabrica = new();

    public void Dispose() => fabrica.Dispose();

    private HashSet<string> RutasMapeadas()
    {
        var fuente = fabrica.Services.GetRequiredService<EndpointDataSource>();
        return fuente.Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []).Select(m => $"{m} {e.RoutePattern.RawText}"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void ElContratoListaVeinticincoEndpoints() => Assert.Equal(25, EndpointsContrato.Length);

    [Fact]
    public void CadaEndpointDelContratoExisteEnElBackend()
    {
        var mapeadas = RutasMapeadas();

        foreach (var (metodo, ruta) in EndpointsContrato)
            Assert.True(mapeadas.Contains($"{metodo} /Gestion/{ruta}"), $"Falta el endpoint {metodo} /Gestion/{ruta}");
    }

    [Fact]
    public void LaFachadaNoExponeRutasFueraDelContrato()
    {
        var esperadas = EndpointsContrato.Select(e => $"{e.Metodo} /Gestion/{e.Ruta}").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extra = RutasMapeadas().Where(r => r.Contains(" /Gestion/", StringComparison.OrdinalIgnoreCase) && !esperadas.Contains(r)).ToList();

        Assert.Empty(extra);
    }

    [Fact]
    public void LaFachadaNoUsaElPrefijoApi() =>
        Assert.DoesNotContain(RutasMapeadas(), r => r.Contains("/api/Gestion", StringComparison.OrdinalIgnoreCase));
}
