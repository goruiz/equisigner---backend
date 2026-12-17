using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

/// <summary>
/// Equivalente al legacy <c>Certificado.ListarByAcronimo(acronimo)</c>: busca el certificado activo por
/// acronimo (en mayusculas) y responde con el sobre legacy (siempre HTTP 200; codigo 500 cuando no hay
/// resultado o ocurre un error).
/// </summary>
public class ObtenerCertificadoPorAcronimoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<RespuestaEnvelopeDto<ObtenerCertificadoPorAcronimoRespuestaDto>> EjecutarAsync(string acronimo, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var acronimoMayusculas = (acronimo ?? string.Empty).ToUpper();

            var certificado = await dbContext.Certificados
                .AsNoTracking()
                .Where(c => c.Acronimo == acronimoMayusculas && !c.EsEliminado && c.Activo)
                .FirstOrDefaultAsync(cancellationToken);

            if (certificado is null)
            {
                return new RespuestaEnvelopeDto<ObtenerCertificadoPorAcronimoRespuestaDto>
                {
                    Codigo = 500,
                    Mensaje = "No existe ninguna persona con esa abreviatura",
                    Datos = null
                };
            }

            return new RespuestaEnvelopeDto<ObtenerCertificadoPorAcronimoRespuestaDto>
            {
                Codigo = 200,
                Mensaje = "Exito",
                Datos = new ObtenerCertificadoPorAcronimoRespuestaDto
                {
                    Certificado = new ObtenerCertificadoPorAcronimoCertificadoDto
                    {
                        Id = certificado.Id,
                        Nombre = certificado.Nombre,
                        Clave = certificado.Clave,
                        Acronimo = certificado.Acronimo,
                        Archivo = certificado.Archivo,
                        Estado = certificado.Activo,
                        Fecha = certificado.FechaCreacion
                    },
                    Base64 = Convert.ToBase64String(certificado.Archivo)
                }
            };
        }
        catch (Exception e)
        {
            return new RespuestaEnvelopeDto<ObtenerCertificadoPorAcronimoRespuestaDto>
            {
                Codigo = 500,
                Mensaje = "Ocurrio un error al listar: " + e.Message,
                Datos = null
            };
        }
    }
}
