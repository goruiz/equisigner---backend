namespace Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;

/// <summary>
/// Datos requeridos para despachar el evento de estado de una Solicitud hacia los sub-sistemas
/// CRM externos configurados en <c>Aplicacion.Metodos</c> (equivalente al legacy
/// <c>ConexionExterna.Guardar</c>): Formulario UAF, Documentos Electronicos, Polizas
/// Electronicas y Autorizacion de Debito.
/// </summary>
public class EnviarRedireccionCrmSolicitudDto
{
    public required Guid EntidadId { get; set; }

    /// <summary>Identificador legacy (long) de la Entidad, usado como tipo_entidad en el payload de Formulario UAF.</summary>
    public required long EntidadIdLegacy { get; set; }

    /// <summary>Identificador legacy (long) de la SubEntidad, usado como subtipo_entidad en el payload de Formulario UAF.</summary>
    public long? SubEntidadIdLegacy { get; set; }

    /// <summary>Identificador legacy (long) de la Aplicacion, usado como idAplicacion en los payloads CRM.</summary>
    public required long AplicacionIdLegacy { get; set; }

    /// <summary>Estado legacy (long, ver <c>ConstantesLegacy.Estados</c>) que origina el despacho.</summary>
    public required long EstadoIdLegacy { get; set; }

    public required int TipoDocumentoEnvio { get; set; }

    public required string Identificacion { get; set; }
    public string? Codigo { get; set; }
    public required Guid IdDependiente { get; set; }
    public string? UrlFirma { get; set; }
    public required string Email { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
