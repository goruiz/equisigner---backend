using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

public static class CrearSolicitudPuntoEntrada
{
    private static readonly JsonSerializerOptions OpcionesLegacy = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    /// <summary>POST /api/equisigner/solicitud - Genera una nueva solicitud de firma electronica.</summary>
    /// <remarks>
    /// Endpoint anonimo (AllowAnonymous): quienes firman son terceros ajenos a la empresa que no
    /// necesariamente cuentan con un mecanismo de autenticacion propio, por lo que no se exige
    /// el JWT que si requieren el resto de operaciones del grupo /api/equisigner/solicitud.
    /// </remarks>
    public static RouteGroupBuilder MapCrearSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/", async (CrearSolicitudSolicitudDto solicitud, CrearSolicitudManejador manejador,
                IFabricaContextoBaseDatos fabricaContexto, ILoggerFactory fabricaLogger, CancellationToken cancellationToken) =>
            {
                try
                {
                    await using var contexto = await fabricaContexto.CrearDbContextEquisignerAsync();
                    var consulta = contexto.EntidadesFirma.AsNoTracking().Include(e => e.Aplicacion);
                    var entidad = await (solicitud.EntidadGuid.HasValue
                        ? consulta.FirstOrDefaultAsync(e => e.Id == solicitud.EntidadGuid.Value, cancellationToken)
                        : consulta.FirstOrDefaultAsync(e => e.IdLegacy == solicitud.Entidad, cancellationToken))
                        ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");
                    if (entidad.IdLegacy is not > 0 || entidad.Aplicacion?.IdLegacy is not > 0)
                        throw new ReglaNegocioException("La entidad o su aplicacion no tiene un identificador legacy valido.");

                    var entidadRespuesta = CrearSolicitudEntidadLegacyDto.Crear(entidad, entidad.IdLegacy.Value, entidad.Aplicacion.IdLegacy.Value);
                    var resultado = await manejador.EjecutarAsync(solicitud);
                    return Results.Json(new CrearSolicitudSobreLegacyDto
                    {
                        Codigo = 200,
                        Mensaje = "Éxito",
                        Datos = CrearSolicitudRespuestaLegacyDto.Crear(resultado, entidadRespuesta, solicitud.SubEntidad ?? 0)
                    }, OpcionesLegacy);
                }
                catch (Exception excepcion) when (excepcion is ValidacionAppException or ReglaNegocioException or NotFoundAppException)
                {
                    fabricaLogger.CreateLogger("CrearSolicitudPuntoEntrada").LogWarning(excepcion,
                        "No se pudo generar la solicitud de firma por una validacion o configuracion de negocio.");
                    var mensaje = excepcion is ValidacionAppException validacion
                        ? string.Join(" ", validacion.Errores)
                        : excepcion.Message;
                    return Results.Json(new CrearSolicitudSobreLegacyDto { Codigo = 500, Mensaje = mensaje }, OpcionesLegacy);
                }
            })
            .WithName("CrearSolicitud")
            .WithSummary("Genera una solicitud y devuelve el sobre compatible con el legacy.")
            .AllowAnonymous()
            .Produces<CrearSolicitudSobreLegacyDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        return grupo;
    }
}
