namespace Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;

/// <summary>Respuesta con los datos de un estado del catalogo de Firmas.</summary>
public class ObtenerTodosEstadosRespuestaDto
{
    public Guid Id { get; set; }

    /// <summary>Identificador numérico legacy (nulo en registros creados directamente en destino).</summary>
    public long? IdLegacy { get; set; }
    public required string Descripcion { get; set; }
    public bool Activo { get; set; }
}
