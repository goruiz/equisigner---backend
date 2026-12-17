using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using FluentValidation;

namespace Equisigner.Features.Gestion.Grupos.ActualizarGrupo;

/// <summary>Datos para actualizar un grupo (el frontend envía siempre los tres campos).</summary>
public class ActualizarGrupoSolicitudDto
{
    public int Id { get; set; }
    public string NombreGrupo { get; set; }
    public bool EstaActivo { get; set; }
}

public class ActualizarGrupoValidador : AbstractValidator<ActualizarGrupoSolicitudDto>
{
    public ActualizarGrupoValidador()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("El campo Id es obligatorio.");
        RuleFor(x => x.NombreGrupo).NotEmpty().WithMessage("El campo NombreGrupo es obligatorio.")
            .MaximumLength(200).WithMessage("El campo NombreGrupo no puede superar 200 caracteres.");
    }
}

/// <summary>Actualiza nombre y estado de un grupo no eliminado.</summary>
public class ActualizarGrupoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<ActualizarGrupoSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<GrupoRespuestaDto> EjecutarAsync(ActualizarGrupoSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var grupo = await ReglasGrupo.ObtenerGrupoAsync(db, solicitud.Id, cancellationToken);

        grupo.NombreGrupo = solicitud.NombreGrupo.Trim();
        grupo.EstaActivo = solicitud.EstaActivo;
        grupo.FechaModificacion = FechaEcuador.Ahora;
        grupo.ModificadoPor = usuarioActual.ObtenerId();
        await db.SaveChangesAsync(cancellationToken);
        return GrupoRespuestaDto.Desde(grupo);
    }
}
