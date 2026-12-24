using Equisigner.Features.Firmas.Notificaciones.Correo;

namespace Equisigner.Features.Firmas.Diagnostico;

public static class DiagnosticoCorreoPuntoEntrada
{
    /// <summary>
    /// POST /api/equisigner/diagnostico/correo?destino=a@b.com - Solo Development: envía un correo de prueba con la configuración SMTP
    /// vigente y devuelve el error exacto si falla. Fuera de Development responde 404.
    /// </summary>
    public static RouteGroupBuilder MapDiagnosticoCorreoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/correo", async (string destino, IServicioCorreo servicioCorreo, IHostEnvironment entorno, CancellationToken cancellationToken) =>
            {
                if (!entorno.IsDevelopment())
                    return Results.NotFound();

                try
                {
                    await servicioCorreo.EnviarAsync(new MensajeCorreo(destino, "Prueba de correo Equisigner",
                        "<p>Este es un correo de prueba enviado por Equisigner. Si lo recibe, el SMTP está configurado correctamente.</p>"), cancellationToken);
                    return Results.Ok(new { enviado = true, destino });
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    return Results.Json(new { enviado = false, mensaje = ex.Message, tipo = ex.GetType().Name }, statusCode: StatusCodes.Status502BadGateway);
                }
            })
            .WithName("DiagnosticoCorreo")
            .WithSummary("Solo Development: envía un correo de prueba con la configuración SMTP vigente.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status502BadGateway);

        return grupo;
    }
}
