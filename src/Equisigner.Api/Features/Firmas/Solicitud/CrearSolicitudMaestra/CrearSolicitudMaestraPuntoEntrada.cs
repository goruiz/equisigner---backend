using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

public static class CrearSolicitudMaestraPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/maestra - Genera una solicitud "maestra" de firma electronica.</summary>
    public static RouteGroupBuilder MapCrearSolicitudMaestraPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/maestra", async (CrearSolicitudMaestraEnvolturaSolicitudDto envoltura, CrearSolicitudMaestraManejador manejador) =>
            {
                if (!Guid.TryParse(envoltura.Entidad, out var entidadGuid))
                    return Results.BadRequest("El campo entidad no es un Guid valido.");

                var archivos = new List<CrearSolicitudMaestraArchivoDto>();
                var lista = envoltura.Archivo ?? [];
                for (var i = 0; i < lista.Count; i++)
                {
                    try
                    {
                        archivos.Add(new CrearSolicitudMaestraArchivoDto
                        {
                            Nombre = $"documento{i + 1}",
                            Extension = "pdf",
                            Tipo = "application/pdf",
                            Base64 = Convert.FromBase64String(lista[i])
                        });
                    }
                    catch (FormatException)
                    {
                        return Results.BadRequest($"El archivo {i + 1} no es un base64 valido.");
                    }
                }

                var solicitud = new CrearSolicitudMaestraSolicitudDto
                {
                    EntidadGuid = entidadGuid,
                    Usuario = envoltura.Usuario,
                    Codigo = envoltura.Codigo,
                    Celular = envoltura.Celular ?? "",
                    Email = envoltura.Email ?? "",
                    EmailNotificantes = envoltura.EmailNotificantes,
                    Archivos = archivos
                };

                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Ok(new RespuestaEnvelopeDto<CrearSolicitudRespuestaDto>
                {
                    Codigo = 200,
                    Mensaje = "Éxito",
                    Datos = resultado
                });
            })
            .WithName("CrearSolicitudMaestra")
            .WithSummary("Genera una solicitud maestra de firma electronica (identificacion autogenerada).")
            .Produces<RespuestaEnvelopeDto<CrearSolicitudRespuestaDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
