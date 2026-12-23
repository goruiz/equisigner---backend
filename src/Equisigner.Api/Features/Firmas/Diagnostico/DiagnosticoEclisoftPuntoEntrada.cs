namespace Equisigner.Features.Firmas.Diagnostico;

public static class DiagnosticoEclisoftPuntoEntrada
{
    /// <summary>
    /// GET /api/equisigner/diagnostico/eclisoft?probar=true - Solo Development: revisa las credenciales de ECLISOFT del catálogo y,
    /// con <c>probar</c>, comprueba conexión y autenticación reales (sin crear solicitudes ni enviar OTP). Fuera de Development responde 404.
    /// </summary>
    public static RouteGroupBuilder MapDiagnosticoEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/eclisoft", async (bool? probar, DiagnosticoEclisoftManejador manejador, IHostEnvironment entorno, CancellationToken cancellationToken) =>
            {
                if (!entorno.IsDevelopment())
                    return Results.NotFound();
                return Results.Ok(await manejador.EjecutarAsync(probar == true, cancellationToken));
            })
            .WithName("DiagnosticoEclisoft")
            .WithSummary("Solo Development: diagnostica la configuración de ECLISOFT (credenciales, conexión y autenticación).")
            .Produces<DiagnosticoEclisoftRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
