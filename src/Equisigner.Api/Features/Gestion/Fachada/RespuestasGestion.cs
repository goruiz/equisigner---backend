using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Gestion.Fachada;

/// <summary>
/// Construye las respuestas HTTP de la fachada: JSON camelCase con los nulos explícitos (el contrato distingue <c>"datos": null</c>
/// de la propiedad ausente) y la envoltura <c>{ datos, codigo, mensaje }</c>.
/// </summary>
public static class RespuestasGestion
{
    /// <summary>Opciones JSON de la fachada.</summary>
    public static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        // Sin escapes innecesarios (acentos, "+" y "/" del base64) en las respuestas.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>HTTP 200 con <c>{ datos, codigo: 200, mensaje }</c>.</summary>
    public static IResult Ok<T>(T datos, string mensaje = "") =>
        Results.Json(new EnvolturaGestion<T>(datos, 200, mensaje), OpcionesJson);

    /// <summary>HTTP 200 con <c>datos: null</c> y el código indicado (p. ej. 404 = sin resultado) para que el frontend lo interprete.</summary>
    public static IResult SinDatos(int codigo, string mensaje) =>
        Results.Json(new EnvolturaGestion<object>(null, codigo, mensaje), OpcionesJson);

    /// <summary>HTTP 200 con <c>{ datos: null, codigo: 200, mensaje }</c> para las operaciones de escritura.</summary>
    public static IResult Escritura(string mensaje) => Ok<object>(null, mensaje);

    /// <summary>Respuesta sin envoltura (arreglo JSON), usada por <c>Documento/Descargar</c>.</summary>
    public static IResult Arreglo<T>(IReadOnlyCollection<T> elementos) => Results.Json(elementos, OpcionesJson);
}
