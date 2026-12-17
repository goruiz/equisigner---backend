using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

public static class CrearSolicitudMasivaPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/masiva - Genera un lote de firmantes (SolicitudDetalle) asociados a una solicitud.</summary>
    public static RouteGroupBuilder MapCrearSolicitudMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/masiva", async (List<CrearSolicitudMasivaItemEnvolturaSolicitudDto> envoltura, CrearSolicitudMasivaManejador manejador) =>
            {
                var items = new List<CrearSolicitudMasivaItemSolicitudDto>();
                for (var i = 0; i < envoltura.Count; i++)
                {
                    var convertido = Convertir(envoltura[i], i + 1, out var error);
                    if (convertido is null)
                        return Results.BadRequest(error);
                    items.Add(convertido);
                }

                var resultado = await manejador.EjecutarAsync(new CrearSolicitudMasivaSolicitudDto { Solicitudes = items });
                return Results.Ok(new RespuestaEnvelopeDto<List<CrearSolicitudMasivaItemResultadoDto>>
                {
                    Codigo = 200,
                    Mensaje = $"Proceso completado. Exitosos: {resultado.Exitosos}, Con error: {resultado.Fallidos}",
                    Datos = resultado.Resultados
                });
            })
            .WithName("CrearSolicitudMasiva")
            .WithSummary("Genera un lote de firmantes (SolicitudDetalle), reportando el resultado por cada elemento.")
            .Produces<RespuestaEnvelopeDto<List<CrearSolicitudMasivaItemResultadoDto>>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }

    private static CrearSolicitudMasivaItemSolicitudDto? Convertir(CrearSolicitudMasivaItemEnvolturaSolicitudDto item, int posicion, out string? error)
    {
        error = null;
        Guid? entidadGuid = null;
        long entidadLegacy = 0;

        var entidadTexto = item.Entidad?.ToString();
        if (Guid.TryParse(entidadTexto, out var guid))
            entidadGuid = guid;
        else if (!long.TryParse(entidadTexto, out entidadLegacy))
        {
            error = $"Elemento {posicion}: el campo entidad no es un Guid ni un identificador valido.";
            return null;
        }

        var archivos = new List<byte[]>();
        foreach (var archivo in item.Archivo ?? [])
        {
            try
            {
                archivos.Add(Convert.FromBase64String(archivo));
            }
            catch (FormatException)
            {
                error = $"Elemento {posicion}: un archivo no es un base64 valido.";
                return null;
            }
        }

        var identificacion = item.Identificacion ?? string.Empty;
        return new CrearSolicitudMasivaItemSolicitudDto
        {
            Entidad = entidadLegacy,
            EntidadGuid = entidadGuid,
            SolicitudId = item.SolicitudId,
            Orden = item.Orden,
            Codigo = item.Codigo,
            Identificacion = identificacion,
            Email = item.Email ?? string.Empty,
            Celular = item.Celular ?? string.Empty,
            EnvioLink = item.EnvioLink,
            Archivo = archivos,
            EmailNotificantes = item.EmailNotificantes,
            Usuario = item.Usuario,
            Cliente = item.Cliente is null ? null : new Firmas.Cliente.EditarCliente.EditarClienteSolicitudDto
            {
                Identificacion = identificacion,
                Nombres = item.Cliente.Nombres,
                ApellidoPaterno = item.Cliente.ApellidoPaterno,
                ApellidoMaterno = item.Cliente.ApellidoMaterno,
                Provincia = item.Cliente.Provincia,
                Ciudad = item.Cliente.Ciudad,
                Direccion = item.Cliente.Direccion
            }
        };
    }
}
