namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <summary>
/// Equivalente a <c>Entidades.GestorDocumental.Finiquito</c> del legacy (respuesta de
/// <c>IConexionExterna.ConsultarDatosFiniquito</c>). Solo expone los campos usados por el
/// reemplazo de placeholders en la trama de subida al Gestor Documental.
/// </summary>
public class FiniquitoDto
{
    public string? sucursal { get; set; }
    public string? ramo { get; set; }
    public string? ramo_reporte_anio { get; set; }
    public string? nro_reclamo { get; set; }
    public string? anio { get; set; }
    public string? cliente { get; set; }
    public string? ced_ruc { get; set; }
    public string? tipo_doc { get; set; }
    public string? nro_liquidacion { get; set; }
    public string? sub_tipo { get; set; }
    public string? nombre_archivo { get; set; }
}
