using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;

/// <summary>
/// Descarga el binario de un <see cref="DocumentoEntidad"/> por su Id, equivalente al legacy
/// "Gestion/Documento/Descargar" (<c>Modelos/Documento.cs::Descargar</c>). Cuando la solicitud
/// asociada esta en estado Firmado y la Entidad tiene configurada una
/// <c>TramaDescargaGestorDocumental</c>, se intenta primero la descarga desde el Gestor Documental
/// externo (REST estandar, o SOAP alterno para la entidad Fianzas, igual que el legacy
/// <c>modeloGestorDocumental.DescargarDocumento</c>/<c>DescargarDocumentoAlterno</c>). Si la
/// integracion externa falla, no aplica, o no hay binario en ninguna de las dos fuentes, se cae en
/// la rama de respaldo local (<c>Base64</c>, equivalente a <c>VerificarBase64</c>/<c>Buscar</c>).
/// </summary>
public class DescargarDocumentoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IGestorDocumentalDescargaClient gestorDocumentalDescargaClient,
    Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos)
{
    private const string IdentificadorCredencialDescarga = "DESCARGARDOCUMENTOGESTORDOCUMENTAL";
    private const string IdentificadorCredencialDescargaAlterno = "DESCARGARDOCUMENTOGESTORDOCUMENTALALTERNO";

    public async Task<(byte[]? Contenido, string? Nombre, string? Extension)> EjecutarAsync(Guid id)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var documento = await dbContext.Documentos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id);

        if (documento is null)
        {
            return (null, null, null);
        }

        var contenidoExterno = await IntentarDescargarDelGestorDocumentalAsync(dbContext, documento);
        if (contenidoExterno is not null)
        {
            return (contenidoExterno, documento.Nombre, documento.Extension);
        }

        var contenidoLocal = await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.LeerContenidoAsync(documento, almacenDocumentos);
        if (contenidoLocal == null)
        {
            return (null, null, null);
        }

        return (contenidoLocal, documento.Nombre, documento.Extension);
    }

    private async Task<byte[]?> IntentarDescargarDelGestorDocumentalAsync(BddEquisignerContext dbContext, DocumentoEntidad documento)
    {
        if (documento.SolicitudId is null)
            return null;

        var solicitud = await dbContext.Solicitudes
            .AsNoTracking()
            .Include(s => s.Entidad)
            .FirstOrDefaultAsync(s => s.Id == documento.SolicitudId);

        if (solicitud?.Entidad is null || string.IsNullOrWhiteSpace(solicitud.Entidad.TramaDescargaGestorDocumental))
            return null;

        var estadoFirmadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Firmado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (estadoFirmadoId == Guid.Empty || solicitud.EstadoId != estadoFirmadoId)
            return null;

        try
        {
            var esFianzas = await dbContext.EntidadesFirma
                .Where(e => e.IdLegacy == ConstantesLegacy.Entidad.Fianzas)
                .Select(e => e.Id)
                .FirstOrDefaultAsync() is var entidadFianzasId
                && entidadFianzasId != Guid.Empty
                && solicitud.EntidadId == entidadFianzasId;

            string? base64;
            if (esFianzas)
            {
                var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialDescargaAlterno);
                if (credencial is null)
                    return null;

                var trama = solicitud.Entidad.TramaDescargaGestorDocumental!
                    .Replace("[NOMBRE_ARCHIVO]", documento.Nombre.Replace("/", "_"));

                base64 = await gestorDocumentalDescargaClient.DescargarDocumentoAlternoAsync(
                    credencial.Url ?? string.Empty, credencial.Token ?? string.Empty, trama);
            }
            else
            {
                var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialDescarga);
                if (credencial is null)
                    return null;

                var trama = solicitud.Entidad.TramaDescargaGestorDocumental!
                    .Replace("[CLASE]", solicitud.Entidad.Clase.ToString())
                    .Replace("[SUBCLASE]", solicitud.Entidad.SubClase.ToString())
                    .Replace("[TIPO_DOCUMENTO_IDENTIDAD]", ObtenerTipoDocumento(solicitud.Identificacion))
                    .Replace("[NOMBRE_ARCHIVO]", documento.Nombre);

                base64 = await gestorDocumentalDescargaClient.DescargarDocumentoAsync(
                    credencial.Url ?? string.Empty, credencial.Token ?? string.Empty, credencial.Token2 ?? string.Empty, trama);
            }

            return string.IsNullOrWhiteSpace(base64) ? null : Convert.FromBase64String(base64);
        }
        catch (Exception)
        {
            // Best-effort: cualquier fallo en la integracion externa cae al respaldo local (Base64).
            return null;
        }
    }

    private static string ObtenerTipoDocumento(string identificacion) => identificacion.Length switch
    {
        10 => "CEDULA",
        13 => "RUC",
        _ => "PASAPORTE"
    };
}
