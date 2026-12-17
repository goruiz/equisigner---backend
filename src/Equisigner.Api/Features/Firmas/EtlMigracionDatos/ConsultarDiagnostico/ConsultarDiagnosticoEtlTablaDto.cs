namespace Equisigner.Features.Firmas.EtlMigracionDatos.ConsultarDiagnostico;

/// <summary>Detalle de la comparacion origen/destino para una tabla del ETL.</summary>
public class ConsultarDiagnosticoEtlTablaDto
{
    public required string NombreTablaDestino { get; set; }
    public string? Detalle { get; set; }
}
