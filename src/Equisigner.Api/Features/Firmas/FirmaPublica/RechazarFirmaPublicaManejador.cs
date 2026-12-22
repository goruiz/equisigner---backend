using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Rechazo desde la página pública: solo recibe el motivo; el resto se toma de la solicitud almacenada y lo ejecuta el flujo existente.</summary>
public class RechazarFirmaPublicaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ResolverFirmaPublicaManejador resolver,
    RechazarSolicitudManejador rechazar)
{
    public const int MaximoMotivo = 300;

    public async Task<FirmaPublicaResultadoDto> EjecutarAsync(Guid guid, RechazarFirmaPublicaSolicitudDto cuerpo, CancellationToken cancellationToken = default)
    {
        var motivo = cuerpo.Motivo?.Trim();
        if (string.IsNullOrEmpty(motivo))
            throw new ValidacionAppException("Indique el motivo del rechazo.");
        if (motivo.Length > MaximoMotivo)
            throw new ValidacionAppException($"El motivo no puede superar {MaximoMotivo} caracteres.");

        ContextoFirmaPublica contexto;
        await using (var db = await fabricaContexto.CrearDbContextEquisignerAsync())
            contexto = await resolver.EjecutarAsync(db, guid, cancellationToken);

        if (contexto.Estado != EstadoFirmaPublica.Pendiente)
            throw new ReglaNegocioException(ResolverFirmaPublicaManejador.MensajeNoDisponible(contexto.Estado));

        var raiz = contexto.Raiz;
        var respuesta = await rechazar.EjecutarAsync(new RechazarSolicitudSolicitudDto
        {
            SolicitudId = raiz.Id,
            EntidadId = raiz.EntidadId,
            Codigo = raiz.Codigo,
            Identificacion = raiz.Identificacion,
            Email = raiz.Email,
            Celular = raiz.Celular,
            MotivoRechazo = motivo
        });

        return new FirmaPublicaResultadoDto
        {
            Estado = EstadoFirmaPublica.Rechazada,
            FechaResultado = respuesta.FechaIngreso,
            Mensaje = "La solicitud fue rechazada."
        };
    }
}
