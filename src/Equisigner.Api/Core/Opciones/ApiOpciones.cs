namespace Equisigner.Core.Opciones;

/// <summary>Configuración de CORS (sección <c>Cors</c>).</summary>
public sealed class CorsOpciones
{
    public const string Seccion = "Cors";

    /// <summary>
    /// Orígenes permitidos (por ejemplo <c>http://localhost:4200</c>). Si está vacío no se habilita ningún origen cruzado.
    /// </summary>
    public string[] OrigenesPermitidos { get; set; } = [];
}

/// <summary>Configuración de Swagger/OpenAPI (sección <c>Swagger</c>).</summary>
public sealed class SwaggerOpciones
{
    public const string Seccion = "Swagger";

    /// <summary>Publica Swagger UI en <c>/swagger</c>. Por defecto activo.</summary>
    public bool Habilitado { get; set; } = true;
}

/// <summary>Configuración de la conversión HTML a PDF con Gotenberg (sección <c>Gotenberg</c>).</summary>
public sealed class GotenbergOpciones
{
    public const string Seccion = "Gotenberg";

    /// <summary>URL base del servicio Gotenberg (endpoint Chromium HTML a PDF).</summary>
    public string Url { get; set; } = string.Empty;
}

/// <summary>Configuración de límites de carga de archivos (sección <c>Limites</c>).</summary>
public sealed class LimitesOpciones
{
    public const string Seccion = "Limites";

    /// <summary>Tamaño máximo del cuerpo de una petición, en bytes. Por defecto 200 MB.</summary>
    public long MaxTamanoCuerpoBytes { get; set; } = 209_715_200;
}

/// <summary>Configuración del motor de trabajos en segundo plano Hangfire (sección <c>Hangfire</c>).</summary>
public sealed class HangfireOpciones
{
    public const string Seccion = "Hangfire";

    /// <summary>Almacenamiento: <c>SqlServer</c> (usa <c>ConnectionStrings:WebApiDatabase</c>) o <c>InMemory</c> (sólo desarrollo/pruebas).</summary>
    public string Almacenamiento { get; set; } = "SqlServer";

    /// <summary>Colas que escucha el servidor. Firma Masiva usa su propia cola <c>firma_masiva</c>.</summary>
    public string[] Colas { get; set; } = ["firma_masiva", "default"];
}
