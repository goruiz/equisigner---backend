namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>
/// Endpoints anónimos de la página pública de firma (<c>/api/equisigner/firma-publica/{id}</c>). El firmante se identifica
/// únicamente por el Guid de su enlace. Complementan (sin sustituir) los endpoints heredados de solicitud, que exponen más datos.
/// </summary>
public static class FirmaPublicaPuntoEntrada
{
    public static RouteGroupBuilder MapFirmaPublicaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ConsultarFirmaPublicaManejador manejador, HttpContext http, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return Results.Ok(await manejador.EjecutarAsync(id, ct));
            })
            .AllowAnonymous()
            .WithName("ConsultarFirmaPublica")
            .WithSummary("Estado y datos mínimos (enmascarados) de la solicitud para la página pública de firma.")
            .Produces<FirmaPublicaDto>()
            .Produces(StatusCodes.Status404NotFound);

        grupo.MapGet("/{id:guid}/documentos/{documentoId:guid}", async (Guid id, Guid documentoId, bool? descargar, DescargarDocumentoFirmaPublicaManejador manejador, HttpContext http, CancellationToken ct) =>
            {
                var (contenido, nombre) = await manejador.EjecutarAsync(id, documentoId, ct);
                http.Response.Headers.CacheControl = "no-store";
                // Sin nombre de archivo el navegador lo muestra en línea (visor embebido); con descargar=true se fuerza la descarga.
                return descargar == true
                    ? Results.File(contenido, "application/pdf", nombre)
                    : Results.File(contenido, "application/pdf");
            })
            .AllowAnonymous()
            .WithName("DescargarDocumentoFirmaPublica")
            .WithSummary("PDF de un documento de la solicitud (en línea, o como descarga con ?descargar=true).")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound);

        grupo.MapPost("/{id:guid}/firmar", async (Guid id, FirmarFirmaPublicaSolicitudDto cuerpo, FirmarFirmaPublicaManejador manejador, CancellationToken ct) =>
                Results.Ok(await manejador.EjecutarAsync(id, cuerpo, ct)))
            .AllowAnonymous()
            .WithName("FirmarFirmaPublica")
            .WithSummary("Firma la solicitud del enlace. 400 si no es firmable o falta aceptación/OTP, 404 si no existe, 503 si hay una firma en curso.")
            .Produces<FirmaPublicaResultadoDto>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        grupo.MapPost("/{id:guid}/rechazar", async (Guid id, RechazarFirmaPublicaSolicitudDto cuerpo, RechazarFirmaPublicaManejador manejador, CancellationToken ct) =>
                Results.Ok(await manejador.EjecutarAsync(id, cuerpo, ct)))
            .AllowAnonymous()
            .WithName("RechazarFirmaPublica")
            .WithSummary("Rechaza la solicitud del enlace indicando el motivo (máx. 300 caracteres).")
            .Produces<FirmaPublicaResultadoDto>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
