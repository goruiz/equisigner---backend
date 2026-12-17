namespace Equisigner.Features.Firmas.EtlMigracionDatos.ConsultarDiagnostico;

/// <summary>Respuesta del diagnostico solo lectura del catalogo ETL de migracion Equisigner.</summary>
public class ConsultarDiagnosticoEtlRespuestaDto
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public List<ConsultarDiagnosticoEtlTablaDto> Tablas { get; set; } = [];
}
