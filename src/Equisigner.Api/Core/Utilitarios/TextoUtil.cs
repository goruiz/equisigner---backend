namespace Equisigner.Core.Utilitarios;

/// <summary>
/// Espejo de <c>Utilitarios/TextoUtil.cs</c> del sistema legacy Equisigner. Centraliza las
/// reglas de saneamiento de texto que en el legacy vivian en los setters de la entidad
/// <c>Entidades/Solicitud.cs</c> (ej. Celular, Email, EmailNotificantes).
/// </summary>
public static class TextoUtil
{
    /// <summary>Devuelve <paramref name="valorDefecto"/> si <paramref name="texto"/> es nulo o vacio.</summary>
    public static string ValorPorDefecto(string? texto, string valorDefecto) =>
        string.IsNullOrEmpty(texto) ? valorDefecto : texto;

    /// <summary>Devuelve cadena vacia si <paramref name="texto"/> es igual (case-insensitive) a <paramref name="valorInvalido"/>.</summary>
    public static string LimpiarSiIgual(string? texto, string valorInvalido)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;
        return texto.Trim().Equals(valorInvalido, StringComparison.OrdinalIgnoreCase) ? string.Empty : texto;
    }

    /// <summary>Devuelve cadena vacia si <paramref name="texto"/> contiene alguna de las <paramref name="palabrasProhibidas"/>.</summary>
    public static string LimpiarSiContiene(string? texto, IEnumerable<string> palabrasProhibidas)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;
        foreach (var palabra in palabrasProhibidas)
        {
            if (texto.Contains(palabra, StringComparison.OrdinalIgnoreCase))
                return string.Empty;
        }
        return texto;
    }
}
