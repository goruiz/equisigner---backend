using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Coordina la validación de un Excel contra los PDFs de una carpeta de envío.
/// </summary>
public sealed class ValidarCargaFirmaMasivaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva,
    LectorExcelFirmaMasiva lectorExcel,
    ValidadorCruceFirmaMasiva validadorCruce,
    IOptions<FirmaMasivaOpciones> opciones)
{
    /// <summary>
    /// Valida la carga sin guardar datos ni modificar archivos.
    /// </summary>
    public async Task<ValidarCargaRespuestaDto> EjecutarAsync(
        Guid entidadId,
        IFormFile? archivo)
    {
        ValidarArchivo(archivo);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var existe = await db.EntidadesFirma
            .AsNoTracking()
            .AnyAsync(entidad => entidad.Id == entidadId && !entidad.EsEliminado);
        if (!existe)
            throw new NotFoundAppException("EntidadFirma", entidadId);

        var rutaEntrada = await configuracionFirmaMasiva.ObtenerRutaEntradaAsync(entidadId);
        var carpetaEntrada = await configuracionFirmaMasiva.ObtenerCarpetaEntradaAsync(entidadId);
        IReadOnlyList<FilaExcelCarga> filas;
        await using (var stream = archivo!.OpenReadStream())
        {
            try
            {
                filas = lectorExcel.Leer(stream, opciones.Value.MaxFilasExcel);
            }
            catch (ValidacionAppException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new ValidacionAppException("El archivo no es un Excel XLSX válido");
            }
        }

        IReadOnlyList<ArchivoPdfEntrada> archivosPdf;
        try
        {
            archivosPdf = new DirectoryInfo(carpetaEntrada).EnumerateFiles()
                .Where(archivoPdf => string.Equals(
                    archivoPdf.Extension, ".pdf", StringComparison.OrdinalIgnoreCase))
                .Select(archivoPdf => new ArchivoPdfEntrada(archivoPdf.Name, archivoPdf.Length))
                .ToList();
        }
        catch (UnauthorizedAccessException)
        {
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");
        }
        catch (IOException)
        {
            throw new ReglaNegocioException("No se puede acceder a la carpeta de Firma Masiva");
        }

        var cruce = validadorCruce.Validar(filas, archivosPdf);
        return new ValidarCargaRespuestaDto
        {
            EntidadId = entidadId,
            RutaEntrada = rutaEntrada,
            TotalFilas = cruce.Filas.Count,
            Listos = cruce.Filas.Count(fila => fila.Estado == EstadoFilaCarga.Listo),
            ConObservaciones = cruce.Filas.Count(fila => fila.Estado != EstadoFilaCarga.Listo),
            PdfSinFila = cruce.PdfSinFila,
            Filas = cruce.Filas
        };
    }

    private static void ValidarArchivo(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
            throw new ValidacionAppException("El archivo Excel es obligatorio y no puede estar vacío");

        if (!string.Equals(Path.GetExtension(archivo.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ValidacionAppException("El archivo debe tener extensión .xlsx");
    }
}
