namespace Equisigner.Features.Firmas.Cliente.EditarCliente;

public static class EditarClientePuntoEntrada
{
    /// <summary>PUT /api/equisigner/cliente - Upsert de un cliente por Identificacion.</summary>
    public static RouteGroupBuilder MapEditarClientePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPut("/", async (EditarClienteSolicitudDto solicitud, EditarClienteManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("EditarCliente")
            .WithSummary("Crea o actualiza un cliente por Identificacion.")
            .Produces<EditarClienteRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
