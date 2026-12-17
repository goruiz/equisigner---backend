using Equisigner.Core.Seguridad;
using FluentValidation;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Certificado.Crear;

public class CrearCertificadoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearCertificadoSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<CrearCertificadoRespuestaDto> EjecutarAsync(CrearCertificadoSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var nuevoCertificado = new CertificadoEntidad
            {
                Id = Guid.NewGuid(),
                Nombre = solicitud.Nombre,
                Clave = solicitud.Clave,
                Acronimo = solicitud.Acronimo,
                Archivo = solicitud.Archivo,
                Activo = true,
                FechaCreacion = FechaEcuador.Ahora,
                CreadoPor = usuarioId
            };

            await dbContext.Certificados.AddAsync(nuevoCertificado);
            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new CrearCertificadoRespuestaDto
            {
                Id = nuevoCertificado.Id,
                Nombre = nuevoCertificado.Nombre,
                Acronimo = nuevoCertificado.Acronimo,
                Activo = nuevoCertificado.Activo
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
