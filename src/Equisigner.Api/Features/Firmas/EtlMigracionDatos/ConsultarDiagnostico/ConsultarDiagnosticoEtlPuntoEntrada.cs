namespace Equisigner.Features.Firmas.EtlMigracionDatos.ConsultarDiagnostico;

public static class ConsultarDiagnosticoEtlPuntoEntrada
{
    /// <summary>GET /api/equisigner/etl-migracion-datos/diagnostico?nombreTabla=Documento - Consulta conteos sin modificar datos.</summary>
    public static RouteGroupBuilder MapConsultarDiagnosticoEtlPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/diagnostico", async (
            string? nombreTabla,
            ConsultarDiagnosticoEtlManejador manejador,
            CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(nombreTabla, cancellationToken)))
            .WithName("ConsultarDiagnosticoEtlEquisigner")
            .WithSummary("Compara conteos de origen y destino. nombreTabla selecciona una tabla destino sin esquema; al omitirlo consulta todo el catalogo.")
            .Produces<ConsultarDiagnosticoEtlRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
