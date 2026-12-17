using Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;

public static class CrearSolicitudesMasivasPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/generar-masivo - Genera un lote de solicitudes completas (equivalente a Solicitud/Generar/Masivo del legacy).</summary>
    public static RouteGroupBuilder MapCrearSolicitudesMasivasPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/generar-masivo", async (List<CrearSolicitudMasivaItemEnvolturaSolicitudDto> envoltura, CrearSolicitudesMasivasManejador manejador) =>
            {
                var solicitudes = new List<Crear.CrearSolicitudSolicitudDto>();
                for (var i = 0; i < envoltura.Count; i++)
                {
                    var convertido = Convertir(envoltura[i], i + 1, out var error);
                    if (convertido is null)
                        return Results.BadRequest(error);
                    solicitudes.Add(convertido);
                }

                var resultado = await manejador.EjecutarAsync(new CrearSolicitudesMasivasSolicitudDto { Solicitudes = solicitudes });
                return Results.Ok(new RespuestaEnvelopeDto<List<CrearSolicitudesMasivasItemResultadoDto>>
                {
                    Codigo = 200,
                    Mensaje = $"Proceso completado. Exitosos: {resultado.Exitosos}, Con error: {resultado.Fallidos}",
                    Datos = resultado.Resultados
                });
            })
            .WithName("CrearSolicitudesMasivas")
            .WithSummary("Genera un lote de solicitudes completas, reportando el resultado por cada elemento.")
            .Produces<RespuestaEnvelopeDto<List<CrearSolicitudesMasivasItemResultadoDto>>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Add(builder => builder.Metadata.Add(new Microsoft.AspNetCore.Mvc.DisableRequestSizeLimitAttribute()));

        return grupo;
    }

    private static Crear.CrearSolicitudSolicitudDto? Convertir(CrearSolicitudMasivaItemEnvolturaSolicitudDto item, int posicion, out string? error)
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

        long? subEntidad = null;
        if (item.SubEntidadId is not null && long.TryParse(item.SubEntidadId.ToString(), out var sub))
            subEntidad = sub;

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
        return new Crear.CrearSolicitudSolicitudDto
        {
            Entidad = entidadLegacy,
            EntidadGuid = entidadGuid,
            SubEntidad = subEntidad,
            Codigo = item.Codigo,
            Identificacion = identificacion,
            Email = item.Email ?? string.Empty,
            Celular = item.Celular ?? string.Empty,
            EnvioLink = item.EnvioLink,
            Archivo = archivos,
            EmailNotificantes = item.EmailNotificantes,
            Usuario = item.Usuario,
            FirmarP12 = item.FirmarP12,
            FirmanteFirmarP12 = item.FirmanteFirmarP12,
            Pagina = item.Pagina,
            ArchivoFormulario = item.ArchivoFormulario,
            Cliente = item.Cliente is null ? null : new Cliente.EditarCliente.EditarClienteSolicitudDto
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
