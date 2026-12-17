namespace Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;

public class SincronizarClienteDesdeMicroservicioSolicitudDto
{
    public required string Identificacion { get; set; }

    /// <summary>Datos del cliente enviados en la trama; se usan si no existen en el microservicio ni en la base local (equivalente al legacy).</summary>
    public EditarCliente.EditarClienteSolicitudDto? Cliente { get; set; }
}
