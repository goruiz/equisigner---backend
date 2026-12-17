using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Reintento.RegistrarReintento;

/// <summary>
/// Equivalente al legacy <c>modeloReintento.Gestionar(Entidades.Reintento reintento, int tipo)</c>
/// (Modelos/Reintento.cs): si no existe un reintento previo para la Solicitud/SolicitudDetalle, lo
/// crea con Numero = 1 (equivalente a <c>Guardar</c>); si ya existe, incrementa Numero en 1 y
/// actualiza Trama/Error (equivalente a <c>Modificar</c>). Se invoca de forma best-effort desde
/// el flujo de firma (equivalente a <c>Solicitud.Firmar</c>/<c>FirmarReproceso</c>), sin interrumpir
/// el flujo principal si el registro del reintento fallara.
/// </summary>
public class RegistrarReintentoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<RegistrarReintentoRespuestaDto> EjecutarAsync(RegistrarReintentoSolicitudDto solicitud)
    {
        if (solicitud.SolicitudId is null && solicitud.SolicitudDetalleId is null)
            throw new ValidacionAppException("Debe indicar SolicitudId o SolicitudDetalleId para registrar el reintento.");

        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var reintentoExistente = solicitud.Tipo == 1
            ? await dbContext.Reintentos.FirstOrDefaultAsync(r => r.SolicitudId == solicitud.SolicitudId)
            : await dbContext.Reintentos.FirstOrDefaultAsync(r => r.SolicitudDetalleId == solicitud.SolicitudDetalleId);

        if (reintentoExistente is null)
        {
            var nuevoReintento = new ReintentoEntidad
            {
                SolicitudId = solicitud.SolicitudId,
                SolicitudDetalleId = solicitud.SolicitudDetalleId,
                Numero = 1,
                Trama = solicitud.Trama,
                Error = solicitud.Error,
                FechaCreacion = fechaActual
            };

            await dbContext.Reintentos.AddAsync(nuevoReintento);
            await dbContext.SaveChangesAsync();

            return new RegistrarReintentoRespuestaDto
            {
                Id = nuevoReintento.Id,
                SolicitudId = nuevoReintento.SolicitudId,
                SolicitudDetalleId = nuevoReintento.SolicitudDetalleId,
                Numero = nuevoReintento.Numero
            };
        }

        reintentoExistente.Numero += 1;
        reintentoExistente.Trama = solicitud.Trama;
        reintentoExistente.Error = solicitud.Error;
        reintentoExistente.FechaModificacion = fechaActual;

        await dbContext.SaveChangesAsync();

        return new RegistrarReintentoRespuestaDto
        {
            Id = reintentoExistente.Id,
            SolicitudId = reintentoExistente.SolicitudId,
            SolicitudDetalleId = reintentoExistente.SolicitudDetalleId,
            Numero = reintentoExistente.Numero
        };
    }
}
