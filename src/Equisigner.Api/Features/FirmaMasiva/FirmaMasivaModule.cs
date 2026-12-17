using Equisigner.Features.FirmaMasiva.CargaEnvio.Entrada;
using Equisigner.Features.FirmaMasiva.CargaEnvio.Plantilla;
using Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadesFirma;
using Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadFirmaPorId;
using Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;
using Equisigner.Features.FirmaMasiva.Envios.ObtenerLotePorId;
using Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;
using Equisigner.Features.FirmaMasiva.Envios.Procesar;
using Equisigner.Features.FirmaMasiva.Envios.Salida;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

namespace Equisigner.Features.FirmaMasiva;

/// <summary>
/// Registro de dependencias y de rutas del módulo Firma Masiva (<c>/api/firma-masiva/...</c>).
/// </summary>
public static class FirmaMasivaModule
{
    /// <summary>Registra las opciones, la lectura/validación de Excel y el trabajo de procesamiento de lotes.</summary>
    public static IServiceCollection AddFirmaMasiva(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<FirmaMasivaOpciones>()
            .Bind(configuracion.GetSection(FirmaMasivaOpciones.Seccion))
            .Validate(o => o.MaxFilasExcel > 0, "FIRMA_MASIVA:MaxFilasExcel debe ser mayor que cero.");

        services.AddScoped<IConfiguracionFirmaMasiva, ConfiguracionFirmaMasivaBaseDatos>();
        services.AddScoped<LectorExcelFirmaMasiva>();
        services.AddScoped<ValidadorCruceFirmaMasiva>();
        services.AddScoped<IPreparadorPdfFirmaMasiva, PreparadorPdfFirmaMasivaSinCambios>();
        services.AddScoped<ProcesarLoteFirmaMasivaTrabajo>();
        // Al firmarse una solicitud de un lote, deja una copia en la carpeta de salida de la entidad (si está configurada).
        services.AddScoped<IObservadorSolicitudFirmada, ObservadorSalidaFirmaMasiva>();

        return services;
    }

    /// <summary>Mapea los endpoints del módulo Firma Masiva bajo <c>/api/firma-masiva</c>.</summary>
    public static IEndpointRouteBuilder MapFirmaMasiva(this RouteGroupBuilder api)
    {
        var grupoEntidad = api.MapGroup("/firma-masiva/entidades").WithTags("Firma masiva - Entidades");
        grupoEntidad.MapObtenerEntidadesFirmaPuntoEntrada();
        grupoEntidad.MapObtenerEntidadFirmaPuntoEntrada();

        var grupoCarga = api.MapGroup("/firma-masiva/carga").WithTags("Firma masiva - Carga");
        grupoCarga.MapObtenerPlantillaFirmaMasivaPuntoEntrada();
        grupoCarga.MapObtenerEntradaFirmaMasivaPuntoEntrada();
        grupoCarga.MapValidarCargaFirmaMasivaPuntoEntrada();

        var grupoEnvios = api.MapGroup("/firma-masiva/envios").WithTags("Firma masiva - Envios");
        grupoEnvios.MapConfirmarEnvioFirmaMasivaPuntoEntrada();
        grupoEnvios.MapObtenerLoteFirmaMasivaPuntoEntrada();
        grupoEnvios.MapObtenerLotesFirmaMasivaPaginadoPuntoEntrada();

        return api;
    }
}
