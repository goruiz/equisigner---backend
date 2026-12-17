using Equisigner.Features.Firmas.Entidad;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>Sobre de respuesta del endpoint legacy de generacion.</summary>
public sealed class CrearSolicitudSobreLegacyDto
{
    public CrearSolicitudRespuestaLegacyDto? Datos { get; set; }
    public int Codigo { get; set; }
    public string? Mensaje { get; set; }
    public string? TokenFirma { get; set; }
}

/// <summary>Solicitud generada con identificadores de catalogo legacy.</summary>
public sealed class CrearSolicitudRespuestaLegacyDto
{
    public Guid Id { get; set; }
    public long EstadoId { get; set; }
    public object? Estado { get; set; }
    public long EntidadId { get; set; }
    public CrearSolicitudEntidadLegacyDto? Entidad { get; set; }
    public long SubEntidadId { get; set; }
    public object? SubEntidad { get; set; }
    public long? TipoId { get; set; }
    public object? Tipo { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? EmailNotificantes { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }

    /// <summary>Construye la respuesta usando los datos de catalogo resueltos antes de crear la solicitud.</summary>
    public static CrearSolicitudRespuestaLegacyDto Crear(CrearSolicitudRespuestaDto resultado, CrearSolicitudEntidadLegacyDto entidad, long subEntidadId) => new()
    {
        Id = resultado.Id,
        EstadoId = ConstantesLegacy.Estados.Guardado,
        EntidadId = entidad.Id,
        Entidad = entidad,
        SubEntidadId = subEntidadId,
        TipoId = ConstantesLegacy.Tipo.Normal,
        Usuario = resultado.Usuario,
        IdDependiente = resultado.IdDependiente,
        Codigo = resultado.Codigo,
        Identificacion = resultado.Identificacion,
        Celular = resultado.Celular,
        Email = resultado.Email,
        FechaIngreso = resultado.FechaIngreso,
        FechaVigencia = resultado.FechaVigencia,
        IngresoGestorDocumental = resultado.IngresoGestorDocumental,
        DescripcionIngresoGestorDocumental = resultado.DescripcionIngresoGestorDocumental,
        SignUuid = resultado.SignUuid,
        DocId = resultado.DocId,
        UrlFirma = resultado.UrlFirma,
        MotivoRechazo = resultado.MotivoRechazo,
        SolicitudValida = resultado.SolicitudValida,
        EmailNotificantes = resultado.EmailNotificantes,
        Pagina = resultado.Pagina,
        FirmarP12 = resultado.FirmarP12,
        FirmanteFirmarP12 = resultado.FirmanteFirmarP12
    };
}

/// <summary>Datos de la entidad en el formato del catalogo legacy.</summary>
public sealed class CrearSolicitudEntidadLegacyDto
{
    public string? Descipcion { get; set; }
    public int? Otp { get; set; }
    public string? TextoContenido { get; set; }
    public string? TextoAceptacion { get; set; }
    public string? TextoRechazo { get; set; }
    public string? TextoRecordatorio { get; set; }
    public string? TextoExpirado { get; set; }
    public int MesesVigencia { get; set; }
    public int Clase { get; set; }
    public int SubClase { get; set; }
    public string? TipoDocumento { get; set; }
    public int SubirGestorDocumental { get; set; }
    public string? TramaSubidaGestorDocumental { get; set; }
    public string? TramaDescargaGestorDocumental { get; set; }
    public long AplicacionId { get; set; }
    public CrearSolicitudAplicacionLegacyDto? Aplicacion { get; set; }
    public int TipoDocumentoEnvio { get; set; }
    public string? PosicionFirma { get; set; }
    public long Id { get; set; }
    public bool? Estado { get; set; }
    public DateTime Fecha { get; set; }

    /// <summary>Proyecta los valores disponibles sin sustituir los campos faltantes del catalogo.</summary>
    public static CrearSolicitudEntidadLegacyDto Crear(EntidadFirmaEntidad entidad, long entidadId, long aplicacionId) => new()
    {
        Descipcion = entidad.Descripcion,
        Otp = entidad.Otp,
        TextoContenido = entidad.TextoContenido,
        TextoAceptacion = entidad.TextoAceptacion,
        TextoRechazo = entidad.TextoRechazo,
        TextoRecordatorio = entidad.TextoRecordatorio,
        TextoExpirado = entidad.TextoExpirado,
        MesesVigencia = entidad.MesesVigencia,
        Clase = entidad.Clase,
        SubClase = entidad.SubClase,
        TipoDocumento = entidad.TipoDocumento,
        SubirGestorDocumental = entidad.SubirGestorDocumental,
        TramaSubidaGestorDocumental = entidad.TramaSubidaGestorDocumental,
        TramaDescargaGestorDocumental = entidad.TramaDescargaGestorDocumental,
        AplicacionId = aplicacionId,
        Aplicacion = new CrearSolicitudAplicacionLegacyDto
        {
            Descipcion = entidad.Aplicacion!.Descripcion,
            UrlRedireccion = entidad.Aplicacion.UrlRedireccion,
            Metodos = entidad.Aplicacion.Metodos,
            Id = aplicacionId,
            Estado = entidad.Aplicacion.Activo,
            Fecha = entidad.Aplicacion.FechaCreacion
        },
        TipoDocumentoEnvio = entidad.TipoDocumentoEnvio,
        PosicionFirma = entidad.PosicionFirma,
        Id = entidadId,
        Fecha = entidad.FechaCreacion
    };
}

/// <summary>Datos de la aplicacion en el formato del catalogo legacy.</summary>
public sealed class CrearSolicitudAplicacionLegacyDto
{
    public string? Descipcion { get; set; }
    public string? UrlRedireccion { get; set; }
    public string? Metodos { get; set; }
    public long Id { get; set; }
    public bool Estado { get; set; }
    public DateTime Fecha { get; set; }
}
