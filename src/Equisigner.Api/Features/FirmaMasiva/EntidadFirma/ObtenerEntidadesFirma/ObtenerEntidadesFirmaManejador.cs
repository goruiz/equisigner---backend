using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadesFirma;

/// <summary>
/// Consulta el catálogo resumido de entidades disponibles para firma.
/// </summary>
public class ObtenerEntidadesFirmaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva)
{
    /// <summary>
    /// Obtiene las entidades no eliminadas, opcionalmente filtradas por descripción.
    /// </summary>
    /// <param name="buscar">Texto opcional a buscar en la entidad o aplicación.</param>
    /// <returns>Catálogo resumido de entidades de firma.</returns>
    public async Task<List<ObtenerEntidadesFirmaRespuestaDto>> EjecutarAsync(string buscar)
    {
        var entidadesActivas = await configuracionFirmaMasiva.ObtenerEntidadesActivasAsync();
        if (entidadesActivas.Count == 0)
            return [];

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = db.EntidadesFirma
            .AsNoTracking()
            .Where(e => entidadesActivas.Contains(e.Id)
                && !e.EsEliminado
                && e.Descripcion != null
                && e.Descripcion.Trim() != "");

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            consulta = consulta.Where(e =>
                e.Descripcion.Contains(buscar)
                || e.Aplicacion.Descripcion.Contains(buscar));
        }

        return await consulta
            .OrderBy(e => e.Aplicacion.Descripcion)
            .ThenBy(e => e.Descripcion)
            .Select(e => new ObtenerEntidadesFirmaRespuestaDto
            {
                Id = e.Id,
                IdLegacy = e.IdLegacy,
                Descripcion = e.Descripcion,
                AplicacionId = e.AplicacionId,
                AplicacionDescripcion = e.Aplicacion.Descripcion,
                MesesVigencia = e.MesesVigencia,
                RequiereOtp = e.Otp == 1,
                SubirGestorDocumental = e.SubirGestorDocumental == 1
            })
            .ToListAsync();
    }
}
