namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.GenerarOtp;

public static class GenerarOtpEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/generar-otp — Solicita a ECLISOFT la generacion del OTP.</summary>
    public static RouteGroupBuilder MapGenerarOtpEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/generar-otp", async (GenerarOtpEclisoftSolicitudDto solicitud, GenerarOtpEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("GenerarOtpEclisoft")
            .WithSummary("Solicita a ECLISOFT la generacion del OTP para la solicitud identificada por signuuid.")
            .Produces<GenerarOtpEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
