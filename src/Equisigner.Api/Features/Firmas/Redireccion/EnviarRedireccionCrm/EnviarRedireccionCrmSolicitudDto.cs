namespace Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;

/// <summary>
/// Datos requeridos para despachar el evento de estado de una solicitud hacia los sistemas CRM
/// externos configurados en <c>Aplicacion.Metodos</c>: Formulario UAF, Documentos Electronicos,
/// Polizas Electronicas y Autorizacion de Debito.
/// </summary>
public class EnviarRedireccionCrmSolicitudDto
{
    public required Guid EntidadId { get; set; }

    /// <summary>Codigo de integracion de la entidad (<c>tipo_entidad</c> en el payload de Formulario UAF).</summary>
    public required long EntidadCodigoIntegracion { get; set; }

    /// <summary>Codigo de integracion de la subentidad (<c>subtipo_entidad</c> en el payload de Formulario UAF).</summary>
    public long? SubEntidadCodigoIntegracion { get; set; }

    /// <summary>Codigo de integracion de la aplicacion (<c>idAplicacion</c> en los payloads CRM).</summary>
    public required long AplicacionCodigoIntegracion { get; set; }

    /// <summary>Codigo numerico del estado que origina el despacho, tal como lo espera el CRM.</summary>
    public required long EstadoCodigoCrm { get; set; }

    public required int TipoDocumentoEnvio { get; set; }

    public required string Identificacion { get; set; }
    public string? Codigo { get; set; }
    public required Guid IdDependiente { get; set; }
    public string? UrlFirma { get; set; }
    public required string Email { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
