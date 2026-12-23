using System.Text;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>
/// Traza didáctica del proceso de firma con <see cref="Console.WriteLine(string)"/>: por cada llamada a Eclisoft muestra
/// qué API se llama, qué se envía y qué devuelve. Solo está activa en Development (o con la variable de entorno
/// <c>EQUISIGNER_TRAZA_FIRMA=1</c>); fuera de eso no escribe nada. La contraseña no se imprime y el token se abrevia.
/// </summary>
internal static class TrazaFirma
{
    private const string Barra = "==============================================================";
    private const int MaxCuerpo = 400;

    private static readonly bool Activa =
        string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase)
        || Environment.GetEnvironmentVariable("EQUISIGNER_TRAZA_FIRMA") == "1";

    /// <summary>Cabecera de un bloque grande (inicio o fin del proceso).</summary>
    public static void Titulo(string titulo, params string[] datos)
    {
        if (!Activa) return;
        var sb = new StringBuilder();
        sb.AppendLine().AppendLine(Barra).AppendLine($" {titulo}").AppendLine(Barra);
        foreach (var dato in datos) sb.AppendLine($" {dato}");
        Console.Write(sb.ToString());
    }

    /// <summary>Línea suelta de contexto (qué decidió o guardó Equisigner entre llamadas).</summary>
    public static void Nota(string texto)
    {
        if (!Activa) return;
        Console.WriteLine($"   >> {texto}");
    }

    /// <summary>Inicio de una llamada a Eclisoft: qué API es, para qué sirve y qué se le envía.</summary>
    public static void Paso(int numero, string nombre, string paraQue, string metodo, string url, params string[] envia)
    {
        if (!Activa) return;
        var sb = new StringBuilder();
        sb.AppendLine().AppendLine($"[PASO {numero}/7] {nombre}");
        sb.AppendLine($"   Para que : {paraQue}");
        sb.AppendLine($"   API      : {metodo} {url}");
        if (envia.Length == 0)
        {
            sb.AppendLine("   ENVIA    : (sin cuerpo)");
        }
        else
        {
            sb.AppendLine("   ENVIA    :");
            foreach (var linea in envia) sb.AppendLine($"              {linea}");
        }
        Console.Write(sb.ToString());
    }

    /// <summary>Respuesta de Eclisoft y qué hace Equisigner con ella.</summary>
    public static void Respuesta(int http, string devuelve, string resultado)
    {
        if (!Activa) return;
        var estado = http is >= 200 and < 300 ? "OK" : "ERROR";
        var sb = new StringBuilder();
        sb.AppendLine($"   DEVUELVE : HTTP {http} ({estado})");
        sb.AppendLine($"              {Recortar(devuelve)}");
        sb.AppendLine($"   RESULTADO: {resultado}");
        Console.Write(sb.ToString());
    }

    /// <summary>Token abreviado: lo suficiente para reconocerlo sin volcarlo entero.</summary>
    public static string Token(string? token) =>
        string.IsNullOrEmpty(token) ? "(vacio)" : $"{token[..Math.Min(10, token.Length)]}... ({token.Length} caracteres)";

    public static string Tamano(long bytes) => bytes < 1024 ? $"{bytes} bytes" : $"{bytes / 1024.0:0.#} KB";

    private static string Recortar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "(vacio)";
        var plano = texto.ReplaceLineEndings(" ").Trim();
        return plano.Length <= MaxCuerpo ? plano : $"{plano[..MaxCuerpo]}... ({plano.Length} caracteres en total)";
    }
}
