using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Cliente.EditarCliente;
using Equisigner.Features.Firmas.Cliente.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;

/// <summary>
/// Consulta el microservicio externo de clientes y sincroniza (upsert) el resultado en la BD
/// local. Equivalente a ConsultaMicroservicio del legacy Equisigner.
/// </summary>
public class SincronizarClienteDesdeMicroservicioManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IClienteMicroservicioClient clienteMicroservicioClient,
    EditarClienteManejador editarClienteManejador)
{
    private const string IdentificadorCredencial = "MICROSERVICIOSCONSULTARCLIENTE";

    public async Task<SincronizarClienteDesdeMicroservicioRespuestaDto> EjecutarAsync(SincronizarClienteDesdeMicroservicioSolicitudDto solicitud)
    {
        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencial)
            ?? throw new NotFoundAppException($"No se encontro la credencial '{IdentificadorCredencial}'.");

        var respuestaMicroservicio = await clienteMicroservicioClient.ConsultarAsync(
            credencial.Url ?? string.Empty,
            credencial.Token ?? string.Empty,
            solicitud.Identificacion);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var clienteLocal = dbContext.Clientes.FirstOrDefault(c => c.Identificacion == solicitud.Identificacion);

        // Equivalente a "cliente.Codigo.Equals(500)" en Solicitud.Generar() del legacy: si el
        // microservicio no responde datos validos y tampoco existe un registro local, la
        // creacion de la Solicitud debe abortar (el legacy nunca llega a crear la Solicitud
        // en este escenario).
        if (respuestaMicroservicio is null && clienteLocal is null && solicitud.Cliente is null)
            throw new ReglaNegocioException("No se pudo consultar los datos del cliente en el microservicio ni en la base local.");

        var datosMicroservicio = respuestaMicroservicio?.data;

        var editarSolicitud = new EditarClienteSolicitudDto
        {
            Identificacion = solicitud.Identificacion,
            Nombres = datosMicroservicio?.cli_nombre ?? clienteLocal?.Nombres ?? solicitud.Cliente?.Nombres,
            ApellidoPaterno = datosMicroservicio?.cli_apellido1 ?? clienteLocal?.ApellidoPaterno ?? solicitud.Cliente?.ApellidoPaterno,
            ApellidoMaterno = datosMicroservicio?.cli_apellido2 ?? clienteLocal?.ApellidoMaterno ?? solicitud.Cliente?.ApellidoMaterno,
            Provincia = datosMicroservicio?.cli_dir_cod_prov ?? clienteLocal?.Provincia ?? solicitud.Cliente?.Provincia,
            Ciudad = datosMicroservicio?.cli_dir_cod_ciudad ?? clienteLocal?.Ciudad ?? solicitud.Cliente?.Ciudad,
            Direccion = datosMicroservicio?.cli_dir_detalle ?? clienteLocal?.Direccion ?? solicitud.Cliente?.Direccion
        };

        var clienteActualizado = await editarClienteManejador.EjecutarAsync(editarSolicitud);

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
}
