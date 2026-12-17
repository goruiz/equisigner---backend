using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadFirmaPorId;

/// <summary>
/// Consulta el detalle de una entidad disponible para firma.
/// </summary>
public class ObtenerEntidadFirmaPorIdManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva)
{
    /// <summary>
    /// Obtiene una entidad por su identificador.
    /// </summary>
    /// <param name="id">Identificador único de la entidad.</param>
    /// <returns>Detalle de la entidad de firma.</returns>
    /// <exception cref="NotFoundAppException">Se lanza si la entidad no existe o fue eliminada.</exception>
    public async Task<ObtenerEntidadFirmaPorIdRespuestaDto> EjecutarAsync(Guid id)
    {
        var entidadesActivas = await configuracionFirmaMasiva.ObtenerEntidadesActivasAsync();
        if (!entidadesActivas.Contains(id))
        {
            throw new NotFoundAppException(
                $"No se encontró una entidad de firma con el identificador: {id}");
        }

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await db.EntidadesFirma
            .AsNoTracking()
            .Where(e => e.Id == id && !e.EsEliminado)
            .Select(e => new ObtenerEntidadFirmaPorIdRespuestaDto
            {
                Id = e.Id,
                IdLegacy = e.IdLegacy,
                Descripcion = e.Descripcion,
                AplicacionId = e.AplicacionId,
                AplicacionDescripcion = e.Aplicacion.Descripcion,
                MesesVigencia = e.MesesVigencia,
                RequiereOtp = e.Otp == 1,
                SubirGestorDocumental = e.SubirGestorDocumental == 1,
                TextoContenido = e.TextoContenido,
                TextoAceptacion = e.TextoAceptacion,
                TextoRechazo = e.TextoRechazo,
                TextoRecordatorio = e.TextoRecordatorio,
                TextoExpirado = e.TextoExpirado,
                PosicionFirma = e.PosicionFirma,
                TipoDocumento = e.TipoDocumento,
                TipoDocumentoEnvio = e.TipoDocumentoEnvio,
                FechaCreacion = e.FechaCreacion,
                FechaModificacion = e.FechaModificacion
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException(
                $"No se encontró una entidad de firma con el identificador: {id}");

        return entidad;
    }
}
