using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Cliente.EditarCliente;
using Equisigner.Features.Firmas.Cliente.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;

/// <summary>
/// Consulta el microservicio externo de clientes y sincroniza (upsert) el resultado en la BD local.
/// Los datos se toman, en este orden, del microservicio, de la base local y de la trama recibida.
/// El microservicio es una fuente de enriquecimiento, no un requisito: si su credencial no esta
/// configurada o no responde, se continua con los datos locales o recibidos y se deja un aviso en el log.
/// </summary>
public class SincronizarClienteDesdeMicroservicioManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IClienteMicroservicioClient clienteMicroservicioClient,
    EditarClienteManejador editarClienteManejador,
    ILogger<SincronizarClienteDesdeMicroservicioManejador> logger)
{
    private const string IdentificadorCredencial = "MICROSERVICIOSCONSULTARCLIENTE";

    public async Task<SincronizarClienteDesdeMicroservicioRespuestaDto> EjecutarAsync(SincronizarClienteDesdeMicroservicioSolicitudDto solicitud)
    {
        var datosMicroservicio = (await ConsultarMicroservicioAsync(solicitud.Identificacion))?.data;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        var clienteLocal = await dbContext.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion);

        var clienteActualizado = await editarClienteManejador.EjecutarAsync(new EditarClienteSolicitudDto
        {
            Identificacion = solicitud.Identificacion,
            Nombres = datosMicroservicio?.cli_nombre ?? clienteLocal?.Nombres ?? solicitud.Cliente?.Nombres,
            ApellidoPaterno = datosMicroservicio?.cli_apellido1 ?? clienteLocal?.ApellidoPaterno ?? solicitud.Cliente?.ApellidoPaterno,
            ApellidoMaterno = datosMicroservicio?.cli_apellido2 ?? clienteLocal?.ApellidoMaterno ?? solicitud.Cliente?.ApellidoMaterno,
            Provincia = datosMicroservicio?.cli_dir_cod_prov ?? clienteLocal?.Provincia ?? solicitud.Cliente?.Provincia,
            Ciudad = datosMicroservicio?.cli_dir_cod_ciudad ?? clienteLocal?.Ciudad ?? solicitud.Cliente?.Ciudad,
            Direccion = datosMicroservicio?.cli_dir_detalle ?? clienteLocal?.Direccion ?? solicitud.Cliente?.Direccion
        });

        return new SincronizarClienteDesdeMicroservicioRespuestaDto
        {
            Id = clienteActualizado.Id,
            Identificacion = clienteActualizado.Identificacion,
            Nombres = clienteActualizado.Nombres,
            ApellidoPaterno = clienteActualizado.ApellidoPaterno,
            ApellidoMaterno = clienteActualizado.ApellidoMaterno,
            Provincia = clienteActualizado.Provincia,
            Ciudad = clienteActualizado.Ciudad,
            Direccion = clienteActualizado.Direccion
        };
    }

    /// <summary>Devuelve la respuesta del microservicio, o <c>null</c> si no esta configurado, no responde o no tiene datos.</summary>
    private async Task<ClienteMicroservicioRespuestaDto?> ConsultarMicroservicioAsync(string identificacion)
    {
        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencial);
        if (credencial is null || string.IsNullOrWhiteSpace(credencial.Url))
        {
            logger.LogWarning("La credencial '{Identificador}' no esta configurada: se omite la consulta del cliente al microservicio.", IdentificadorCredencial);
            return null;
        }

        try
        {
            return await clienteMicroservicioClient.ConsultarAsync(credencial.Url, credencial.Token ?? string.Empty, identificacion);
        }
        catch (Exception excepcion) when (excepcion is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            logger.LogWarning(excepcion, "No se pudo consultar el cliente {Identificacion} en el microservicio; se usan los datos locales o recibidos.", identificacion);
            return null;
        }
    }
}
