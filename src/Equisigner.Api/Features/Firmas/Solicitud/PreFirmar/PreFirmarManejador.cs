using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Equivalente al metodo <c>Firma.PreFirmar</c> del legacy Equisigner: encola de forma
/// asincrona la solicitud de firma en Azure Service Bus (cola configurada en la credencial
/// "CONEXIONCOLASAZURE") y marca <c>SolicitudValida = 1</c> en la solicitud correspondiente.
/// Retorna el mismo sobre <c>IRespuesta&lt;bool&gt;</c> (codigo/mensaje/datos) que el legacy,
/// para no romper el contrato con el front que ya consume este endpoint.
/// </summary>
public class PreFirmarManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaPreFirmaClient)
{
    private const string IdentificadorColaAzure = "CONEXIONCOLASAZURE";

    public async Task<RespuestaEnvelopeDto<bool>> EjecutarAsync(PreFirmarSolicitudDto datos)
    {
        var credencialAzure = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaAzure);
        if (credencialAzure is null)
        {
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

            await colaPreFirmaClient.EnviarMensajeAsync(
                credencialAzure.Token ?? string.Empty,
                credencialAzure.Usuario ?? string.Empty,
                mensajeJson);

            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
            var solicitud = await dbContext.Solicitudes.FirstOrDefaultAsync(s => s.Id == datos.Guid);
            if (solicitud is not null)
            {
                solicitud.SolicitudValida = 1;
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
            return new RespuestaEnvelopeDto<bool>
            {
                Codigo = 500,
                Datos = false,
                Mensaje = e.Message
            };
        }
    }
}
