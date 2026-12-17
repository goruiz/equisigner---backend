namespace Equisigner.Features.Firmas.EtlMigracionDatos.MigrarDatos;

public static class MigrarDatosEtlPuntoEntrada
{
    /// <summary>POST /api/equisigner/etl-migracion-datos/migrar - Migra la tabla indicada en nombreTabla o todo el catalogo si se omite.</summary>
    public static RouteGroupBuilder MapMigrarDatosEtlPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/migrar", async (
            MigrarDatosEtlSolicitudDto solicitud,
            MigrarDatosEtlManejador manejador,
            CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("MigrarDatosEtlEquisigner")
            .WithSummary("Migra desde legacy la tabla destino indicada en nombreTabla, sin esquema. Si se omite, conserva la migracion completa con tablasExcluidas opcionales. Requiere token de seguridad.")
            .Produces<MigrarDatosEtlRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
