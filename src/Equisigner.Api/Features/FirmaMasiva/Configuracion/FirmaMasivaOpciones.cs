namespace Equisigner.Features.FirmaMasiva.Configuracion;

/// <summary>
/// Configuración general de Firma Masiva (sección <see cref="Seccion"/> del appsettings).
/// </summary>
public sealed class FirmaMasivaOpciones
{
    /// <summary>Nombre de la sección en appsettings.</summary>
    public const string Seccion = "FIRMA_MASIVA";

    /// <summary>Carpeta raíz de las entradas/salidas de Firma Masiva en Windows.</summary>
    public string Raiz { get; set; } = string.Empty;

    /// <summary>Carpeta raíz de las entradas/salidas de Firma Masiva en Linux.</summary>
    public string Raiz_linux { get; set; } = string.Empty;

    /// <summary>Máximo de filas de datos admitidas en el Excel de carga.</summary>
    public int MaxFilasExcel { get; set; } = 5000;
}
