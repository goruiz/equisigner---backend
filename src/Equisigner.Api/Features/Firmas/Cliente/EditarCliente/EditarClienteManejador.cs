using Equisigner.Core.Seguridad;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Cliente.EditarCliente;

/// <summary>
/// Upsert unificado de cliente por Identificacion (equivalente a Guardar/Modificar del legacy).
/// Aplica saneamiento de valores por defecto en los campos vacios, tal como el legacy.
/// </summary>
public class EditarClienteManejador(IFabricaContextoBaseDatos fabricaContexto, IUsuarioActual usuarioActual)
{
    public async Task<EditarClienteRespuestaDto> EjecutarAsync(EditarClienteSolicitudDto solicitud)
    {
        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var cliente = dbContext.Clientes.FirstOrDefault(c => c.Identificacion == solicitud.Identificacion);

            var nombres = string.IsNullOrWhiteSpace(solicitud.Nombres) ? "..." : solicitud.Nombres;
            var apellidoPaterno = string.IsNullOrWhiteSpace(solicitud.ApellidoPaterno) ? "..." : solicitud.ApellidoPaterno;
            var apellidoMaterno = string.IsNullOrWhiteSpace(solicitud.ApellidoMaterno) ? "..." : solicitud.ApellidoMaterno;
            var direccion = string.IsNullOrWhiteSpace(solicitud.Direccion) ? "..." : solicitud.Direccion;
            var provincia = string.IsNullOrWhiteSpace(solicitud.Provincia) ? "PICHINCHA" : solicitud.Provincia;
            var ciudad = string.IsNullOrWhiteSpace(solicitud.Ciudad) ? "QUITO" : solicitud.Ciudad;

            if (cliente is null)
            {
                cliente = new ClienteEntidad
                {
                    Id = Guid.NewGuid(),
                    Identificacion = solicitud.Identificacion,
                    Nombres = nombres,
                    ApellidoPaterno = apellidoPaterno,
                    ApellidoMaterno = apellidoMaterno,
                    Provincia = provincia,
                    Ciudad = ciudad,
                    Direccion = direccion,
                    FechaCreacion = FechaEcuador.Ahora,
                    CreadoPor = usuarioId
                };

                dbContext.Clientes.Add(cliente);
            }
            else
            {
                cliente.Nombres = nombres;
                cliente.ApellidoPaterno = apellidoPaterno;
                cliente.ApellidoMaterno = apellidoMaterno;
                cliente.Provincia = provincia;
                cliente.Ciudad = ciudad;
                cliente.Direccion = direccion;
                cliente.FechaModificacion = FechaEcuador.Ahora;
                cliente.ModificadoPor = usuarioId;
            }

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new EditarClienteRespuestaDto
            {
                Id = cliente.Id,
                Identificacion = cliente.Identificacion,
                Nombres = cliente.Nombres,
                ApellidoPaterno = cliente.ApellidoPaterno,
                ApellidoMaterno = cliente.ApellidoMaterno,
                Provincia = cliente.Provincia,
                Ciudad = cliente.Ciudad,
                Direccion = cliente.Direccion
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
