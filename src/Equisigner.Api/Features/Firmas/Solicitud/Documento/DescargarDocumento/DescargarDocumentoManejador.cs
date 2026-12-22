using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento.Infraestructura;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;

/// <summary>
/// Descarga el binario de un <see cref="DocumentoEntidad"/> por su Id. Cuando la solicitud
/// asociada esta en estado Firmado y la Entidad tiene configurada una
/// <c>TramaDescargaGestorDocumental</c>, se intenta primero la descarga desde el Gestor Documental
/// externo (REST estandar, o SOAP alterno para la entidad Fianzas). Si la integracion externa falla,
/// no aplica, o no hay binario, se cae en el almacen local de documentos.
/// </summary>
public class DescargarDocumentoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IGestorDocumentalDescargaClient gestorDocumentalDescargaClient,
    IAlmacenDocumentos almacenDocumentos)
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

        var contenidoLocal = await documento.LeerContenidoAsync(almacenDocumentos);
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
            .Include(s => s.Estado)
            .FirstOrDefaultAsync(s => s.Id == documento.SolicitudId);

        if (solicitud?.Entidad is null || string.IsNullOrWhiteSpace(solicitud.Entidad.TramaDescargaGestorDocumental))
            return null;

        if (solicitud.Estado?.Codigo != CodigosCatalogo.Estados.Firmado)
            return null;

        try
        {
            var esFianzas = solicitud.Entidad.Codigo == CodigosCatalogo.Entidades.Fianzas;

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
            // Best-effort: cualquier fallo en la integracion externa cae al almacen local.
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
