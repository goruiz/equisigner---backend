namespace Equisigner.Core.Utilitarios;

/// <summary>Resultado de una consulta paginada: total de registros (sin paginar), página (base 1), tamaño y elementos de la página.</summary>
public sealed record ResultadoPaginado<T>(int Total, int Pagina, int TamanoPagina, IReadOnlyList<T> Elementos)
{
    /// <summary>Normaliza página y tamaño con los mismos criterios que <see cref="PaginacionExtensiones.ApplyPaging{T}"/>.</summary>
    public static (int Pagina, int TamanoPagina) Normalizar(int pagina, int tamanoPagina) =>
        (pagina < 1 ? 1 : pagina, tamanoPagina <= 0 ? PaginacionExtensiones.TamanoPaginaPorDefecto : tamanoPagina);
}
