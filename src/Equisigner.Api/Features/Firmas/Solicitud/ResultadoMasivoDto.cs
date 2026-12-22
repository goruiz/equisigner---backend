namespace Equisigner.Features.Firmas.Solicitud;

/// <summary>Resultado individual de un elemento dentro de un lote de creacion masiva.</summary>
/// <typeparam name="T">Lo que se creo para el elemento (solicitud o detalle de solicitud).</typeparam>
public class ResultadoMasivoItemDto<T>
{
    public string? Identificacion { get; set; }
    public bool Exitoso { get; set; }
    public T? Solicitud { get; set; }
    public string? Mensaje { get; set; }
}

/// <summary>Resultado consolidado de un lote: ningun fallo individual detiene al resto.</summary>
/// <typeparam name="T">Lo que se creo por cada elemento.</typeparam>
public class ResultadoMasivoDto<T>
{
    public int Exitosos { get; set; }
    public int Fallidos { get; set; }
    public List<ResultadoMasivoItemDto<T>> Resultados { get; set; } = [];

    public static ResultadoMasivoDto<T> Desde(List<ResultadoMasivoItemDto<T>> resultados) => new()
    {
        Exitosos = resultados.Count(r => r.Exitoso),
        Fallidos = resultados.Count(r => !r.Exitoso),
        Resultados = resultados
    };
}
