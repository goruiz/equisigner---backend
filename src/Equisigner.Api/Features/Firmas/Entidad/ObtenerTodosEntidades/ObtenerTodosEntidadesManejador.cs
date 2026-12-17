using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;

/// <summary>Retorna el catalogo completo de configuraciones de entidad de firma (Equisigner), incluyendo su Aplicacion relacionada, excluyendo eliminadas logicamente.</summary>
public class ObtenerTodosEntidadesManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosEntidadesRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.EntidadesFirma
            .AsNoTracking()
            .Include(e => e.Aplicacion)
            .Where(e => !e.EsEliminado)
            .Select(e => new ObtenerTodosEntidadesRespuestaDto
            {
                Id = e.Id,
                IdLegacy = e.IdLegacy,
                Descripcion = e.Descripcion,
                Otp = e.Otp,
                MesesVigencia = e.MesesVigencia,
                Clase = e.Clase,
                SubClase = e.SubClase,
                TipoDocumento = e.TipoDocumento,
                SubirGestorDocumental = e.SubirGestorDocumental,
                TipoDocumentoEnvio = e.TipoDocumentoEnvio,
                PosicionFirma = e.PosicionFirma,
                AplicacionId = e.AplicacionId,
                AplicacionDescripcion = e.Aplicacion != null ? e.Aplicacion.Descripcion : null
            })
            .ToListAsync();
    }
}
