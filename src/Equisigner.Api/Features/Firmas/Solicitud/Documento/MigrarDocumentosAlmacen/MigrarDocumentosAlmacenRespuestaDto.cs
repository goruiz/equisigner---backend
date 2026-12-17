namespace Equisigner.Features.Firmas.Solicitud.Documento.MigrarDocumentosAlmacen;

/// <summary>Resultado de un lote de migracion de documentos al almacen de archivos.</summary>
public class MigrarDocumentosAlmacenRespuestaDto
{
    /// <summary>Documentos migrados en el lote.</summary>
    public int Migrados { get; set; }

    /// <summary>Documentos que fallaron en el lote.</summary>
    public int Fallidos { get; set; }

    /// <summary>Documentos que aun conservan el contenido en la base de datos.</summary>
    public int Pendientes { get; set; }
}
