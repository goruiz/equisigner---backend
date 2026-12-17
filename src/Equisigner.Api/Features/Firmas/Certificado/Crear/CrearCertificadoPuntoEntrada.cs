namespace Equisigner.Features.Firmas.Certificado.Crear;

public static class CrearCertificadoPuntoEntrada
{
    /// <summary>POST /api/equisigner/certificado - Crea un nuevo certificado digital.</summary>
    public static RouteGroupBuilder MapCrearCertificadoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/", async (CrearCertificadoEnvolturaSolicitudDto envoltura, CrearCertificadoManejador manejador) =>
            {
                var texto = string.IsNullOrWhiteSpace(envoltura.Base64) ? envoltura.Certificado?.Archivo : envoltura.Base64;
                byte[] archivo;
                try
                {
                    archivo = string.IsNullOrWhiteSpace(texto) ? [] : Convert.FromBase64String(texto);
                }
                catch (FormatException)
                {
                    return Results.BadRequest(new { mensaje = "El archivo del certificado no es un base64 válido." });
                }

                var solicitud = new CrearCertificadoSolicitudDto
                {
                    Nombre = envoltura.Certificado?.Nombre ?? string.Empty,
                    Clave = envoltura.Certificado?.Clave ?? string.Empty,
                    Acronimo = envoltura.Certificado?.Acronimo ?? string.Empty,
                    Archivo = archivo
                };
                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Created($"/api/equisigner/certificado/{resultado.Id}", resultado);
            })
            .WithName("CrearCertificado")
            .WithSummary("Crea un nuevo certificado digital.")
            .Produces<CrearCertificadoRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
