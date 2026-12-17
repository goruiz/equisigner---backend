namespace Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;

/// <summary>Representa una configuracion de entidad de firma (Equisigner), incluyendo su aplicacion relacionada.</summary>
public class ObtenerTodosEntidadesRespuestaDto
{
    public required Guid Id { get; set; }

    /// <summary>Identificador numérico legacy (nulo en registros creados directamente en destino).</summary>
    public long? IdLegacy { get; set; }
    public required string Descripcion { get; set; }
    public int? Otp { get; set; }
    public required int MesesVigencia { get; set; }
    public required int Clase { get; set; }
    public required int SubClase { get; set; }
    public string? TipoDocumento { get; set; }
    public required int SubirGestorDocumental { get; set; }
    public required int TipoDocumentoEnvio { get; set; }
    public string? PosicionFirma { get; set; }
    public required Guid AplicacionId { get; set; }
    public string? AplicacionDescripcion { get; set; }
}
