namespace Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;

/// <summary>Respuesta con los datos de un estado del catalogo de Firmas.</summary>
public class ObtenerTodosEstadosRespuestaDto
{
    public Guid Id { get; set; }

    /// <summary>Código estable del estado (p. ej. <c>FIRMADO</c>).</summary>
    public required string Codigo { get; set; }
    public required string Descripcion { get; set; }
    public bool Activo { get; set; }
}
