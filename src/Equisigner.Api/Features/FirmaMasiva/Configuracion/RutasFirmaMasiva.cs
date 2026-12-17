using Equisigner.Core.Excepciones;

namespace Equisigner.Features.FirmaMasiva.Configuracion;

internal static class RutasFirmaMasiva
{
    internal const string MensajeEntidadNoHabilitada =
        "El tipo de documento no está habilitado para envío masivo";

    internal static bool EsConfiguracionValida(
        bool activo,
        string? rutaEntrada,
        bool guardarFirmadosEnSalida,
        string? rutaSalida)
    {
        return activo
            && EsRutaRelativaSegura(rutaEntrada)
            && (!guardarFirmadosEnSalida || EsRutaRelativaSegura(rutaSalida));
    }

    internal static async Task<string> ObtenerCarpetaEntradaAsync(
        FirmaMasivaOpciones opciones,
        string rutaEntrada)
    {
        var raiz = OperatingSystem.IsWindows() ? opciones.Raiz : opciones.Raiz_linux;
        if (string.IsNullOrWhiteSpace(raiz))
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");

        var rutaRaiz = Path.GetFullPath(raiz);
        var rutaCompleta = Path.GetFullPath(Path.Combine(rutaRaiz, ConvertirSeparadores(rutaEntrada)));
        if (!EstaDentroDe(rutaCompleta, rutaRaiz))
            throw new ValidacionAppException(MensajeEntidadNoHabilitada);

        if (!Directory.Exists(rutaRaiz))
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");

        if (!Directory.Exists(rutaCompleta))
        {
            throw new ValidacionAppException(
                $"No existe la carpeta de entrada del tipo de documento ({rutaEntrada})");
        }

        return rutaCompleta;
    }

    /// <summary>
    /// Resuelve la carpeta OUT (Raiz o Raiz_linux + RutaSalida) y la crea si no existe, como el legacy.
    /// La ruta debe ser relativa, sin "." ni "..", y quedar dentro de la raíz.
    /// </summary>
    internal static string ObtenerCarpetaSalida(FirmaMasivaOpciones opciones, string rutaSalida)
    {
        if (!EsRutaRelativaSegura(rutaSalida))
        {
            throw new ReglaNegocioException(
                $"La ruta de salida configurada para el tipo de documento no es válida ({rutaSalida}); debe ser relativa a la raíz de Firma Masiva");
        }

        var raiz = OperatingSystem.IsWindows() ? opciones.Raiz : opciones.Raiz_linux;
        if (string.IsNullOrWhiteSpace(raiz))
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");

        var rutaRaiz = Path.GetFullPath(raiz);
        var rutaCompleta = Path.GetFullPath(Path.Combine(rutaRaiz, ConvertirSeparadores(rutaSalida.Trim())));
        if (!EstaDentroDe(rutaCompleta, rutaRaiz))
        {
            throw new ReglaNegocioException(
                $"La ruta de salida configurada para el tipo de documento no es válida ({rutaSalida}); debe ser relativa a la raíz de Firma Masiva");
        }

        if (!Directory.Exists(rutaRaiz))
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");

        Directory.CreateDirectory(rutaCompleta);
        return rutaCompleta;
    }

    private static bool EsRutaRelativaSegura(string? ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
            return false;

        var valor = ruta.Trim();
        if (Path.IsPathRooted(valor))
            return false;

        var segmentos = valor.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        return segmentos.Length > 0
            && segmentos.All(segmento => segmento is not ("." or "..")
                && segmento.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);
    }

    private static string ConvertirSeparadores(string ruta)
    {
        return ruta.Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
    }

    private static bool EstaDentroDe(string ruta, string raiz)
    {
        var rutaNormalizada = AsegurarSeparadorFinal(Path.GetFullPath(ruta));
        var raizNormalizada = AsegurarSeparadorFinal(Path.GetFullPath(raiz));
        return rutaNormalizada.StartsWith(raizNormalizada, StringComparison.OrdinalIgnoreCase);
    }

    private static string AsegurarSeparadorFinal(string ruta)
    {
        return ruta.EndsWith(Path.DirectorySeparatorChar) ? ruta : ruta + Path.DirectorySeparatorChar;
    }
}
