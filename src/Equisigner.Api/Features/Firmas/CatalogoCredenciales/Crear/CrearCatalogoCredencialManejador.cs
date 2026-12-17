using Equisigner.Core.Seguridad;
using FluentValidation;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.CatalogoCredenciales.Crear;

public class CrearCatalogoCredencialManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearCatalogoCredencialSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<CrearCatalogoCredencialRespuestaDto> EjecutarAsync(CrearCatalogoCredencialSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var credencial = new CatalogoCredencialEntidad
            {
                Id = Guid.NewGuid(),
                Url = solicitud.Url,
                Token = solicitud.Token,
                Token2 = solicitud.Token2,
                Usuario = solicitud.Usuario,
                Contrasena = solicitud.Contrasena,
                Otp = solicitud.Otp,
                Identificador = solicitud.Identificador,
                Entorno = solicitud.Entorno,
                PlantillaHtml = solicitud.PlantillaHtml,
                Activo = solicitud.Activo,
                FechaCreacion = FechaEcuador.Ahora,
                CreadoPor = usuarioId
            };

            dbContext.CatalogoCredenciales.Add(credencial);

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new CrearCatalogoCredencialRespuestaDto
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
