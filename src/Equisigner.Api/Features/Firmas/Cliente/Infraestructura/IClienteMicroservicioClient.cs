namespace Equisigner.Features.Firmas.Cliente.Infraestructura;

/// <summary>
/// Cliente de infraestructura para el microservicio externo de consulta de clientes. Aisla la
/// integracion externa del Manejador de negocio.
/// </summary>
public interface IClienteMicroservicioClient
{
    /// <summary>
    /// Consulta el microservicio externo por identificacion. Retorna null si el microservicio
    /// responde codigo "500" (el fallback a BD local lo resuelve el Manejador que invoca este
    /// cliente, no esta clase).
    /// </summary>
    Task<ClienteMicroservicioRespuestaDto?> ConsultarAsync(string url, string token, string identificacion);
}
