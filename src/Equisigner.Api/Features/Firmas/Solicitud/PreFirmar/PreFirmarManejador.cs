using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Encola de forma asíncrona la solicitud de firma en Azure Service Bus (cola configurada en la credencial
/// "CONEXIONCOLASAZURE") y marca <c>SolicitudValida = 1</c> en la solicitud correspondiente.
/// Lanza <see cref="NotFoundAppException"/> si la solicitud o la credencial de la cola no existen.
/// </summary>
public class PreFirmarManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaPreFirmaClient)
{
    private const string IdentificadorColaAzure = "CONEXIONCOLASAZURE";

    public async Task EjecutarAsync(PreFirmarSolicitudDto datos, CancellationToken cancellationToken = default)
    {
        var credencialAzure = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaAzure)
            ?? throw new NotFoundAppException($"No existe la credencial '{IdentificadorColaAzure}' con los datos de la cola de Azure.");

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        var solicitud = await dbContext.Solicitudes.FirstOrDefaultAsync(s => s.Id == datos.Guid, cancellationToken)
            ?? throw new NotFoundAppException("No se encontró la solicitud a pre-firmar.");

        await colaPreFirmaClient.EnviarMensajeAsync(
            credencialAzure.Token ?? string.Empty,
            credencialAzure.Usuario ?? string.Empty,
            JsonSerializer.Serialize(datos));

        solicitud.SolicitudValida = 1;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
