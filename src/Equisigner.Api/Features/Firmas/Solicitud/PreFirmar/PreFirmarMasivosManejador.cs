using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

/// <summary>
/// Encola de forma asíncrona la firma masiva en Azure Service Bus (cola configurada en la credencial
/// "CONEXIONCOLASMASIVAAZURE") y marca <c>SolicitudValida = 1</c> en el SolicitudDetalle correspondiente.
/// Lanza <see cref="NotFoundAppException"/> si el detalle o la credencial de la cola no existen.
/// </summary>
public class PreFirmarMasivosManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaPreFirmaClient,
    ILogger<PreFirmarMasivosManejador> logger)
{
    private const string IdentificadorColaMasivaAzure = "CONEXIONCOLASMASIVAAZURE";

    public async Task EjecutarAsync(PreFirmarMasivoSolicitudDto datos, CancellationToken cancellationToken = default)
    {
        var credencialAzure = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaMasivaAzure)
            ?? throw new NotFoundAppException($"No existe la credencial '{IdentificadorColaMasivaAzure}' con los datos de la cola de Azure.");

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        var solicitudDetalle = await dbContext.SolicitudesDetalle.FirstOrDefaultAsync(s => s.Id == datos.Guid, cancellationToken)
            ?? throw new NotFoundAppException("No se encontró el firmante a pre-firmar.");

        logger.LogInformation(
            "PreFirmarMasivos: encolando. Guid={Guid}, Cola={Cola}, TokenVacio={TokenVacio}",
            datos.Guid, credencialAzure.Usuario, string.IsNullOrWhiteSpace(credencialAzure.Token));

        await colaPreFirmaClient.EnviarMensajeAsync(
            credencialAzure.Token ?? string.Empty,
            credencialAzure.Usuario ?? string.Empty,
            JsonSerializer.Serialize(datos));

        solicitudDetalle.SolicitudValida = 1;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
