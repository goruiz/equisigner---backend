using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Equivalente al metodo <c>Firma.PreFirmarMasivos</c> del legacy Equisigner: encola de forma
/// asincrona la solicitud de firma masiva en Azure Service Bus (cola configurada en la
/// credencial "CONEXIONCOLASMASIVAAZURE") y marca <c>SolicitudValida = 1</c> en el
/// SolicitudDetalle correspondiente. Retorna el mismo sobre <c>IRespuesta&lt;bool&gt;</c>
/// (codigo/mensaje/datos) que el legacy, para no romper el contrato con el front.
/// </summary>
public class PreFirmarMasivosManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaPreFirmaClient,
    ILogger<PreFirmarMasivosManejador> logger)
{
    private const string IdentificadorColaMasivaAzure = "CONEXIONCOLASMASIVAAZURE";

    public async Task<RespuestaEnvelopeDto<bool>> EjecutarAsync(PreFirmarMasivoSolicitudDto datos)
    {
        var credencialAzure = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaMasivaAzure);
        if (credencialAzure is null)
        {
            logger.LogError("PreFirmarMasivos: no existe la credencial {Identificador}", IdentificadorColaMasivaAzure);
            return new RespuestaEnvelopeDto<bool>
            {
                Codigo = 500,
                Datos = false,
                Mensaje = "No se encontro la URL de las colas de Azure"
            };
        }

        try
        {
            var mensajeJson = JsonSerializer.Serialize(datos);

            logger.LogInformation(
                "PreFirmarMasivos: encolando. Guid={Guid}, Cola={Cola}, TokenVacio={TokenVacio}",
                datos.Guid, credencialAzure.Usuario, string.IsNullOrWhiteSpace(credencialAzure.Token));

            await colaPreFirmaClient.EnviarMensajeAsync(
                credencialAzure.Token ?? string.Empty,
                credencialAzure.Usuario ?? string.Empty,
                mensajeJson);

            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
            var solicitudDetalle = await dbContext.SolicitudesDetalle.FirstOrDefaultAsync(s => s.Id == datos.Guid);
            if (solicitudDetalle is not null)
            {
                solicitudDetalle.SolicitudValida = 1;
                await dbContext.SaveChangesAsync();
            }

            return new RespuestaEnvelopeDto<bool>
            {
                Codigo = 200,
                Datos = true,
                Mensaje = "Éxito"
            };
        }
        catch (Exception e)
        {
            logger.LogError(e, "PreFirmarMasivos: error al encolar. Guid={Guid}", datos.Guid);
            return new RespuestaEnvelopeDto<bool>
            {
                Codigo = 500,
                Datos = false,
                Mensaje = e.Message
            };
        }
    }
}
