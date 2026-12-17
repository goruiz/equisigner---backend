namespace Equisigner.Core.Utilitarios;

/// <summary>Extensiones de paginación para consultas <see cref="IQueryable{T}"/>.</summary>
public static class PaginacionExtensiones
{
    /// <summary>Tamaño de página por defecto cuando el solicitado es menor o igual a cero.</summary>
    public const int TamanoPaginaPorDefecto = 10;

    /// <summary>
    /// Aplica Skip/Take. Una página menor que 1 se trata como 1 y un tamaño menor o igual a 0 como
    /// <see cref="TamanoPaginaPorDefecto"/>.
    /// </summary>
    public static IQueryable<T> ApplyPaging<T>(this IQueryable<T> consulta, int pageNumber, int pageSize)
    {
        if (pageSize <= 0) pageSize = TamanoPaginaPorDefecto;
        if (pageNumber < 1) pageNumber = 1;

        return consulta.Skip((pageNumber - 1) * pageSize).Take(pageSize);
    }
}
