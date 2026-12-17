using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;
using Equisigner.Features.Gestion.Entidades.ObtenerEntidadesPermitidasPorUsuario;
using Equisigner.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Solicitudes.ConsultarSolicitudes;

/// <summary>
/// Filtros de la consulta paginada de solicitudes del portal. Los identificadores de estado, entidad y tipo son los numéricos públicos
/// (<c>IdLegacy</c>); las fechas llegan en UTC y se interpretan como días de Ecuador.
/// </summary>
public class ConsultarSolicitudesSolicitudDto
{
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = PaginacionExtensiones.TamanoPaginaPorDefecto;
    public string Identificacion { get; set; }
    public string SolicitudId { get; set; }
    public long? EstadoId { get; set; }
    public long? EntidadId { get; set; }
    public long? TipoId { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }

    /// <summary>Filtros de seguridad de un usuario no administrador.</summary>
    public int? UsuarioEntidadId { get; set; }
    public string UsuarioEntidadEmail { get; set; }
}

public class ConsultarSolicitudesValidador : AbstractValidator<ConsultarSolicitudesSolicitudDto>
{
    /// <summary>Tamaño máximo de página admitido (la UI ofrece 10, 20 y 50).</summary>
    public const int TamanoPaginaMaximo = 200;

    public ConsultarSolicitudesValidador()
    {
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(0).WithMessage("El campo page no puede ser negativo.");
        RuleFor(x => x.TamanoPagina).InclusiveBetween(0, TamanoPaginaMaximo)
            .WithMessage($"El campo pageSize debe estar entre 0 y {TamanoPaginaMaximo}.");
        RuleFor(x => x).Must(x => x.FechaInicio is null || x.FechaFin is null || x.FechaInicio <= x.FechaFin)
            .WithMessage("La fecha de inicio no puede ser posterior a la fecha de fin.");
    }
}

/// <summary>
/// Caso de uso de la consulta de solicitudes del portal: traduce los identificadores públicos a los internos, restringe las
/// entidades de un usuario no administrador según sus grupos y delega la búsqueda paginada en <see cref="BuscarSolicitudesManejador"/>.
/// </summary>
public class ConsultarSolicitudesManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    BuscarSolicitudesManejador buscarSolicitudes,
    ObtenerEntidadesPermitidasPorUsuarioManejador entidadesPermitidas,
    IValidator<ConsultarSolicitudesSolicitudDto> validador)
{
    public async Task<ResultadoPaginado<BuscarSolicitudesPaginadoRespuestaDto>> EjecutarAsync(
        ConsultarSolicitudesSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var (pagina, tamano) = ResultadoPaginado<int>.Normalizar(solicitud.Pagina, solicitud.TamanoPagina);
        var vacio = new ResultadoPaginado<BuscarSolicitudesPaginadoRespuestaDto>(0, pagina, tamano, []);

        var filtros = new BuscarSolicitudesSolicitudDto
        {
            Identificacion = solicitud.Identificacion?.Trim(),
            SolicitudIdTexto = solicitud.SolicitudId?.Trim(),
            FechaIngresoDesde = ConvertirInicio(solicitud.FechaInicio),
            FechaIngresoHasta = ConvertirFin(solicitud.FechaFin)
        };

        await using (var db = await fabricaContexto.CrearDbContextEquisignerAsync())
        {
            // Un identificador público que no existe no puede coincidir con ninguna solicitud.
            if (solicitud.EstadoId.HasValue)
            {
                var id = await db.Estados.AsNoTracking().Where(e => e.IdLegacy == solicitud.EstadoId).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(cancellationToken);
                if (id is null) return vacio;
                filtros.EstadoId = id;
            }

            if (solicitud.EntidadId.HasValue)
            {
                var id = await db.EntidadesFirma.AsNoTracking().Where(e => e.IdLegacy == solicitud.EntidadId).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(cancellationToken);
                if (id is null) return vacio;
                filtros.EntidadId = id;
            }

            if (solicitud.TipoId.HasValue)
            {
                var id = await db.Tipos.AsNoTracking().Where(t => t.IdLegacy == solicitud.TipoId).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(cancellationToken);
                if (id is null) return vacio;
                filtros.TipoId = id;
            }
        }

        filtros.EntidadIdsPermitidas = await entidadesPermitidas.EjecutarAsync(
            new EntidadesPermitidasSolicitudDto { UsuarioId = solicitud.UsuarioEntidadId, Email = solicitud.UsuarioEntidadEmail },
            cancellationToken);

        if (filtros.EntidadIdsPermitidas is { Count: 0 })
            return vacio;

        return await buscarSolicitudes.EjecutarPaginadoAsync(filtros, pagina, tamano, cancellationToken);
    }

    /// <summary>Instante UTC enviado por el frontend a hora local de Ecuador (la fecha de ingreso se guarda en hora de Ecuador).</summary>
    public static DateTime? ConvertirInicio(DateTime? fechaUtc) => fechaUtc is null ? null : ALocal(fechaUtc.Value);

    /// <summary>
    /// Igual que <see cref="ConvertirInicio"/>; si la hora local resultante es 00:00 (día elegido sin hora) el rango es inclusivo
    /// hasta el final de ese día.
    /// </summary>
    public static DateTime? ConvertirFin(DateTime? fechaUtc)
    {
        if (fechaUtc is null) return null;
        var local = ALocal(fechaUtc.Value);
        return local.TimeOfDay == TimeSpan.Zero ? local.Date.AddDays(1).AddTicks(-1) : local;
    }

    private static DateTime ALocal(DateTime fecha) => FechaEcuador.ConvertirDesdeUtc(
        fecha.Kind == DateTimeKind.Local ? fecha.ToUniversalTime() : fecha);
}
