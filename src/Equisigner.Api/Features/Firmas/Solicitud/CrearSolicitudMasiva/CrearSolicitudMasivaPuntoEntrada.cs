namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

public static class CrearSolicitudMasivaPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/masiva - Genera un lote de firmantes (SolicitudDetalle) asociados a una solicitud.</summary>
    public static RouteGroupBuilder MapCrearSolicitudMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/masiva", async (List<CrearSolicitudMasivaItemSolicitudDto> items, CrearSolicitudMasivaManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(items)))
            .WithName("CrearSolicitudMasiva")
            .WithSummary("Genera un lote de firmantes (SolicitudDetalle), reportando el resultado por cada elemento.")
            .Produces<ResultadoMasivoDto<CrearSolicitudMasivaDetalleRespuestaDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
