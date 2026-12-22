namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>
/// Solicitud de firma recien creada. Es la respuesta publica de <c>POST /api/equisigner/solicitud</c> y el
/// resultado de los flujos de creacion masiva y maestra. Los identificadores de catalogo son <c>Guid</c>.
/// </summary>
public class CrearSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public Guid EstadoId { get; set; }
    public Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public Guid? TipoId { get; set; }
    public string? Usuario { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public string? UrlFirma { get; set; }
    public string? EmailNotificantes { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }

    /// <summary>Proyecta una solicitud persistida a la respuesta publica.</summary>
    public static CrearSolicitudRespuestaDto Desde(SolicitudEntidad s) => new()
    {
        Id = s.Id,
        EstadoId = s.EstadoId,
        EntidadId = s.EntidadId,
        SubEntidadId = s.SubEntidadId,
        TipoId = s.TipoId,
        Usuario = s.Usuario,
        Codigo = s.Codigo,
        Identificacion = s.Identificacion,
        Celular = s.Celular,
        Email = s.Email,
        FechaIngreso = s.FechaIngreso,
        FechaVigencia = s.FechaVigencia,
        UrlFirma = s.UrlFirma,
        EmailNotificantes = s.EmailNotificantes,
        Pagina = s.Pagina,
        FirmarP12 = s.FirmarP12,
        FirmanteFirmarP12 = s.FirmanteFirmarP12
    };
}
