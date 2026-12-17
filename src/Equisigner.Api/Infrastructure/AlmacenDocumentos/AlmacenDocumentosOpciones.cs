namespace Equisigner.Infrastructure.AlmacenDocumentos;

/// <summary>
/// Opciones de configuracion (seccion <c>AlmacenDocumentos</c>).
/// </summary>
public class AlmacenDocumentosOpciones
{
    public const string Seccion = "AlmacenDocumentos";

    /// <summary>Ruta raiz de la carpeta compartida (ej. \\servidor\documentos).</summary>
    public string RutaRaiz { get; set; } = string.Empty;
}
