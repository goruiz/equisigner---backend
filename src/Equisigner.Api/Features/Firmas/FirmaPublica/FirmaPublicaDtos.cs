namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Estado de una solicitud visto desde la página pública de firma.</summary>
public enum EstadoFirmaPublica
{
    /// <summary>Vigente y sin resultado: el firmante puede firmar o rechazar.</summary>
    Pendiente,
    /// <summary>Ya fue firmada.</summary>
    Firmada,
    /// <summary>El firmante la rechazó.</summary>
    Rechazada,
    /// <summary>Fue anulada por el solicitante.</summary>
    Anulada,
    /// <summary>Pasó la fecha de vigencia sin resultado.</summary>
    Vencida,
    /// <summary>Existe pero ya no admite acciones (enlace invalidado o en un estado intermedio).</summary>
    NoDisponible
}

/// <summary>Documento listado para el firmante (sin binario).</summary>
public sealed class DocumentoFirmaPublicaDto
{
    public required Guid Id { get; init; }
    public required string Nombre { get; init; }
    public required string Extension { get; init; }
}

/// <summary>Vista reducida de la solicitud para el firmante: no incluye identificadores de proveedor, tramas ni datos de contacto completos.</summary>
public sealed class FirmaPublicaDto
{
    public required Guid Id { get; init; }
    public required EstadoFirmaPublica Estado { get; init; }
    public string? Entidad { get; init; }
    public string? NombreFirmante { get; init; }
    public required string IdentificacionEnmascarada { get; init; }
    public required string EmailEnmascarado { get; init; }
    public required DateTime FechaVigencia { get; init; }
    /// <summary>Fecha de la firma o del rechazo, si aplica.</summary>
    public DateTime? FechaResultado { get; init; }
    public string? MotivoRechazo { get; init; }
    /// <summary>La entidad exige código de verificación (OTP) al firmar.</summary>
    public required bool RequiereOtp { get; init; }
    public required bool PuedeFirmar { get; init; }
    public required List<DocumentoFirmaPublicaDto> Documentos { get; init; }
}

/// <summary>Cuerpo de <c>POST /firma-publica/{id}/firmar</c>.</summary>
public sealed class FirmarFirmaPublicaSolicitudDto
{
    /// <summary>El firmante confirma que revisó el documento y acepta firmarlo.</summary>
    public bool AceptaTerminos { get; set; }
    /// <summary>Código de verificación (obligatorio solo si la entidad lo exige).</summary>
    public string? Otp { get; set; }
}

/// <summary>Cuerpo de <c>POST /firma-publica/{id}/rechazar</c>.</summary>
public sealed class RechazarFirmaPublicaSolicitudDto
{
    public string? Motivo { get; set; }
}

/// <summary>Resultado de firmar o rechazar.</summary>
public sealed class FirmaPublicaResultadoDto
{
    public required EstadoFirmaPublica Estado { get; init; }
    public DateTime? FechaResultado { get; init; }
    public required string Mensaje { get; init; }
}
