using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Gestion.Dominio;
using Equisigner.Infrastructure.Persistence;
using FluentValidation;

namespace Equisigner.Features.Gestion.Grupos.CrearGrupo;

/// <summary>Datos para crear un grupo.</summary>
public class CrearGrupoSolicitudDto
{
    public string NombreGrupo { get; set; }
}

public class CrearGrupoValidador : AbstractValidator<CrearGrupoSolicitudDto>
{
    public CrearGrupoValidador()
    {
        RuleFor(x => x.NombreGrupo).NotEmpty().WithMessage("El campo NombreGrupo es obligatorio.")
            .MaximumLength(200).WithMessage("El campo NombreGrupo no puede superar 200 caracteres.");
    }
}

/// <summary>Crea un grupo, siempre activo (el frontend no envía <c>estaActivo</c> al crear).</summary>
public class CrearGrupoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearGrupoSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<GrupoRespuestaDto> EjecutarAsync(CrearGrupoSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var grupo = new Grupo
        {
            NombreGrupo = solicitud.NombreGrupo.Trim(),
            EstaActivo = true,
            FechaCreacion = FechaEcuador.Ahora,
            CreadoPor = usuarioActual.ObtenerId()
        };
        db.Grupos.Add(grupo);
        await db.SaveChangesAsync(cancellationToken);
        return GrupoRespuestaDto.Desde(grupo);
    }
}
