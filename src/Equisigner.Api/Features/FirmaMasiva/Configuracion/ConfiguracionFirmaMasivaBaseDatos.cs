using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.FirmaMasiva.Configuracion;

/// <summary>
/// Obtiene la configuración activa de Firma Masiva desde Equisigner.
/// </summary>
public sealed class ConfiguracionFirmaMasivaBaseDatos(
    IFabricaContextoBaseDatos fabricaContexto,
    IOptions<FirmaMasivaOpciones> opciones)
    : IConfiguracionFirmaMasiva
{
    private readonly FirmaMasivaOpciones opciones = opciones.Value;

    public async Task<IReadOnlyList<Guid>> ObtenerEntidadesActivasAsync()
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var configuraciones = await db.ConfiguracionesFirmaMasiva
            .AsNoTracking()
            .Where(configuracion => !configuracion.EsEliminado && configuracion.Activo)
            .Select(configuracion => new
            {
                configuracion.EntidadId,
                configuracion.RutaEntrada,
                configuracion.GuardarFirmadosEnSalida,
                configuracion.RutaSalida
            })
            .ToListAsync();

        return configuraciones
            .Where(configuracion => RutasFirmaMasiva.EsConfiguracionValida(
                true,
                configuracion.RutaEntrada,
                configuracion.GuardarFirmadosEnSalida,
                configuracion.RutaSalida))
            .Select(configuracion => configuracion.EntidadId)
            .ToList();
    }

    public async Task<string> ObtenerRutaEntradaAsync(Guid entidadId)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var rutaEntrada = await db.ConfiguracionesFirmaMasiva
            .AsNoTracking()
            .Where(configuracion => configuracion.EntidadId == entidadId
                && !configuracion.EsEliminado
                && configuracion.Activo)
            .Select(configuracion => new
            {
                configuracion.RutaEntrada,
                configuracion.GuardarFirmadosEnSalida,
                configuracion.RutaSalida
            })
            .FirstOrDefaultAsync();

        if (rutaEntrada is null || !RutasFirmaMasiva.EsConfiguracionValida(
                true,
                rutaEntrada.RutaEntrada,
                rutaEntrada.GuardarFirmadosEnSalida,
                rutaEntrada.RutaSalida))
        {
            throw new ValidacionAppException(
                RutasFirmaMasiva.MensajeEntidadNoHabilitada);
        }

        return rutaEntrada.RutaEntrada.Trim();
    }

    public async Task<string> ObtenerCarpetaEntradaAsync(Guid entidadId)
    {
        var rutaEntrada = await ObtenerRutaEntradaAsync(entidadId);
        return await RutasFirmaMasiva.ObtenerCarpetaEntradaAsync(opciones, rutaEntrada);
    }

    public async Task<string> ObtenerCarpetaSalidaAsync(Guid entidadId)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var configuracion = await db.ConfiguracionesFirmaMasiva
            .AsNoTracking()
            .Where(configuracion => configuracion.EntidadId == entidadId && !configuracion.EsEliminado)
            .Select(configuracion => new
            {
                configuracion.GuardarFirmadosEnSalida,
                configuracion.RutaSalida
            })
            .FirstOrDefaultAsync();

        if (configuracion is null || !configuracion.GuardarFirmadosEnSalida)
            return null;

        return RutasFirmaMasiva.ObtenerCarpetaSalida(opciones, configuracion.RutaSalida);
    }
}
