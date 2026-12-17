using Equisigner.Core.Seguridad;
using FluentValidation;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Certificado.Editar;

public class EditarCertificadoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<EditarCertificadoSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<EditarCertificadoRespuestaDto> EjecutarAsync(Guid id, EditarCertificadoSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var certificado = await dbContext.Certificados.FindAsync(id);
            if (certificado is null || certificado.EsEliminado)
                throw new NotFoundAppException("Certificado", id);

            certificado.Nombre = solicitud.Nombre;
            certificado.Clave = solicitud.Clave;
            certificado.Acronimo = solicitud.Acronimo;
            certificado.Archivo = solicitud.Archivo;
            certificado.Activo = solicitud.Activo;
            certificado.FechaModificacion = FechaEcuador.Ahora;
            certificado.ModificadoPor = usuarioId;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new EditarCertificadoRespuestaDto
            {
                Id = certificado.Id,
                Nombre = certificado.Nombre,
                Acronimo = certificado.Acronimo,
                Activo = certificado.Activo
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
