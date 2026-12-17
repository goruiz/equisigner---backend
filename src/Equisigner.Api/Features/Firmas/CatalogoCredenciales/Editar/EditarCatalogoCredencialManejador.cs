using Equisigner.Core.Seguridad;
using FluentValidation;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.CatalogoCredenciales.Editar;

public class EditarCatalogoCredencialManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<EditarCatalogoCredencialSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<EditarCatalogoCredencialRespuestaDto> EjecutarAsync(Guid id, EditarCatalogoCredencialSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var credencial = await dbContext.CatalogoCredenciales.FindAsync(id);
            if (credencial is null || credencial.EsEliminado)
                throw new NotFoundAppException("CatalogoCredencial", id);

            credencial.Url = solicitud.Url;
            credencial.Token = solicitud.Token;
            credencial.Token2 = solicitud.Token2;
            credencial.Usuario = solicitud.Usuario;
            credencial.Contrasena = solicitud.Contrasena;
            credencial.Otp = solicitud.Otp;
            credencial.Identificador = solicitud.Identificador;
            credencial.Entorno = solicitud.Entorno;
            credencial.PlantillaHtml = solicitud.PlantillaHtml;
            credencial.Activo = solicitud.Activo;
            credencial.FechaModificacion = FechaEcuador.Ahora;
            credencial.ModificadoPor = usuarioId;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new EditarCatalogoCredencialRespuestaDto
            {
                Id = credencial.Id,
                Identificador = credencial.Identificador,
                Activo = credencial.Activo
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
