using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

/// <summary>
/// Busca el certificado activo por acrónimo (sin distinguir mayúsculas). Lanza <see cref="NotFoundAppException"/> si no existe.
/// </summary>
public class ObtenerCertificadoPorAcronimoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<ObtenerCertificadoPorAcronimoRespuestaDto> EjecutarAsync(string acronimo, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var acronimoMayusculas = (acronimo ?? string.Empty).Trim().ToUpperInvariant();

        var certificado = await dbContext.Certificados
            .AsNoTracking()
            .Where(c => c.Acronimo == acronimoMayusculas && !c.EsEliminado && c.Activo)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException("No existe ningún certificado activo con ese acrónimo.");

        return new ObtenerCertificadoPorAcronimoRespuestaDto
        {
            Id = certificado.Id,
            Nombre = certificado.Nombre,
            Clave = certificado.Clave,
            Acronimo = certificado.Acronimo,
            Activo = certificado.Activo,
            FechaCreacion = certificado.FechaCreacion,
            ArchivoBase64 = Convert.ToBase64String(certificado.Archivo)
        };
    }
}
