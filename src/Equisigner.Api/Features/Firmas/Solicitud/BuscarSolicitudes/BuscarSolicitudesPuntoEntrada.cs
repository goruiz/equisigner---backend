namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;

public static class BuscarSolicitudesPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud — Busca solicitudes de firma aplicando filtros opcionales por query string.</summary>
    public static RouteGroupBuilder MapBuscarSolicitudesPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (
            Guid? estadoId,
            Guid? entidadId,
            Guid? tipoId,
            string? identificacion,
            string? usuario,
            DateTime? fechaIngresoDesde,
            DateTime? fechaIngresoHasta,
            BuscarSolicitudesManejador manejador) =>
        {
            var filtros = new BuscarSolicitudesSolicitudDto
            {
                EstadoId = estadoId,
                EntidadId = entidadId,
                TipoId = tipoId,
                Identificacion = identificacion,
                Usuario = usuario,
                FechaIngresoDesde = fechaIngresoDesde,
                FechaIngresoHasta = fechaIngresoHasta
            };

            return Results.Ok(await manejador.EjecutarAsync(filtros));
        })
            .WithName("BuscarSolicitudes")
            .WithSummary("Busca solicitudes de firma aplicando filtros opcionales.")
            .Produces<List<BuscarSolicitudesRespuestaDto>>();

        return grupo;
    }
}
