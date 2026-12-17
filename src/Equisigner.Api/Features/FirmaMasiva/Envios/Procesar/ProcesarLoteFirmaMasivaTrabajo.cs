using Hangfire;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.FirmaMasiva.Envios.Procesar;

/// <summary>
/// Trabajo de Hangfire que procesa un lote de Firma Masiva: crea una solicitud de EquiSigner por cada fila
/// Pendiente, una por una, y guarda el avance fila a fila para que sobreviva a un reinicio.
/// </summary>
public sealed class ProcesarLoteFirmaMasivaTrabajo(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva,
    CrearSolicitudManejador crearSolicitud,
    IPreparadorPdfFirmaMasiva preparadorPdf,
    ILogger<ProcesarLoteFirmaMasivaTrabajo> logger)
{
    public const string Cola = "firma_masiva";
    private const string CarpetaProcesados = "_PROCESADOS";
    private const int MaxLongitudError = 1000;

    [Queue(Cola)]
    [AutomaticRetry(Attempts = 0)]
    public async Task EjecutarAsync(Guid loteId)
    {
        var iniciado = false;
        var cerrado = false;
        try
        {
            await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
            var lote = await db.LotesFirmaMasiva
                .Include(l => l.Detalles)
                .FirstOrDefaultAsync(l => l.Id == loteId);

            if (lote is null || lote.EsEliminado)
            {
                logger.LogWarning("Lote de Firma Masiva {LoteId} no existe o está eliminado; no se procesa.", loteId);
                return;
            }
            if (lote.Estado is EstadoLoteFirmaMasiva.Terminado or EstadoLoteFirmaMasiva.TerminadoConErrores)
            {
                logger.LogInformation("Lote de Firma Masiva {LoteId} ya está {Estado}; no se procesa de nuevo.", loteId, lote.Estado);
                return;
            }

            iniciado = true;
            var ahora = FechaEcuador.Ahora;
            lote.Estado = EstadoLoteFirmaMasiva.Procesando;
            lote.FechaInicioProceso ??= ahora;
            lote.FechaModificacion = ahora;
            await db.SaveChangesAsync();

            string carpetaEntrada;
            long idLegacy;
            try
            {
                carpetaEntrada = await configuracionFirmaMasiva.ObtenerCarpetaEntradaAsync(lote.EntidadId);
                var entidad = await db.EntidadesFirma
                    .AsNoTracking()
                    .Where(e => e.Id == lote.EntidadId && !e.EsEliminado)
                    .Select(e => new { e.IdLegacy })
                    .FirstOrDefaultAsync()
                    ?? throw new ReglaNegocioException("El tipo de documento ya no existe");
                idLegacy = entidad.IdLegacy
                    ?? throw new ReglaNegocioException("El tipo de documento no tiene identificador legacy; no se puede enviar");
            }
            catch (Exception excepcion) when (excepcion is ValidacionAppException or ReglaNegocioException)
            {
                var mensaje = ObtenerMensaje(excepcion);
                logger.LogWarning("Lote de Firma Masiva {LoteId} no se puede procesar: {Mensaje}", loteId, mensaje);
                foreach (var detalle in lote.Detalles.Where(d => d.Estado == EstadoEnvioDetalle.Pendiente))
                {
                    detalle.Estado = EstadoEnvioDetalle.Error;
                    detalle.Error = mensaje;
                    detalle.FechaModificacion = FechaEcuador.Ahora;
                }
                await CerrarAsync(db, lote);
                cerrado = true;
                return;
            }

            // La fecha de inicio (no la del momento de cada fila) mantiene todos los PDFs del lote en una carpeta.
            var carpetaProcesados = Path.Combine(
                carpetaEntrada,
                CarpetaProcesados,
                $"{lote.FechaInicioProceso!.Value:yyyyMMdd}_{lote.Id:N}");

            var pendientes = lote.Detalles
                .Where(d => d.Estado == EstadoEnvioDetalle.Pendiente)
                .OrderBy(d => d.FilaExcel)
                .ToList();
            foreach (var detalle in pendientes)
            {
                await ProcesarFilaAsync(db, lote, detalle, idLegacy, carpetaEntrada, carpetaProcesados);
            }

            await CerrarAsync(db, lote);
            cerrado = true;
        }
        catch (Exception excepcion)
        {
            logger.LogError(excepcion, "Error al procesar el lote de Firma Masiva {LoteId}.", loteId);
            throw;
        }
        finally
        {
            if (iniciado && !cerrado)
                await LiberarLoteInterrumpidoAsync(loteId);
        }
    }

    private async Task ProcesarFilaAsync(
        BddEquisignerContext db,
        LoteFirmaMasivaEntidad lote,
        LoteFirmaMasivaDetalleEntidad detalle,
        long idLegacy,
        string carpetaEntrada,
        string carpetaProcesados)
    {
        // Idempotencia: la solicitud ya se creó en una ejecución anterior que no llegó a cambiar el estado.
        if (detalle.SolicitudId is not null)
        {
            detalle.Estado = EstadoEnvioDetalle.Enviado;
            detalle.FechaModificacion = FechaEcuador.Ahora;
            await db.SaveChangesAsync();
            return;
        }

        var nombrePdf = Path.GetFileName(detalle.ArchivoPdf);
        var rutaPdf = Path.Combine(carpetaEntrada, nombrePdf);
        CrearSolicitudRespuestaDto respuesta;
        try
        {
            if (!File.Exists(rutaPdf))
                throw new ReglaNegocioException("El PDF ya no está en la carpeta de entrada");

            var pdf = await File.ReadAllBytesAsync(rutaPdf);
            pdf = await preparadorPdf.PrepararAsync(lote.EntidadId, pdf, CancellationToken.None);

            respuesta = await crearSolicitud.EjecutarAsync(new CrearSolicitudSolicitudDto
            {
                Entidad = idLegacy,
                Identificacion = detalle.Identificacion,
                Email = detalle.Correo,
                Celular = detalle.Celular,
                EnvioLink = 1,
                Archivo = [pdf],
                EmailNotificantes = detalle.CorreoCopia,
                Codigo = detalle.Codigo,
                Usuario = lote.UsuarioEmail
            });
        }
        catch (Exception excepcion)
        {
            // Una fila con error nunca detiene el lote.
            logger.LogWarning(excepcion,
                "Fila {FilaExcel} del lote de Firma Masiva {LoteId} con error.", detalle.FilaExcel, lote.Id);
            detalle.Estado = EstadoEnvioDetalle.Error;
            detalle.Error = ObtenerMensaje(excepcion);
            detalle.Intentos++;
            detalle.FechaModificacion = FechaEcuador.Ahora;
            await db.SaveChangesAsync();
            return;
        }

        // Se guarda en cuanto la solicitud existe; si este guardado falla, la excepción detiene el lote.
        var ahora = FechaEcuador.Ahora;
        detalle.SolicitudId = respuesta.Id;
        detalle.Estado = EstadoEnvioDetalle.Enviado;
        detalle.Error = null;
        detalle.FechaEnvio = ahora;
        detalle.Intentos++;
        detalle.FechaModificacion = ahora;
        await db.SaveChangesAsync();

        try
        {
            Directory.CreateDirectory(carpetaProcesados);
            File.Move(rutaPdf, Path.Combine(carpetaProcesados, nombrePdf), overwrite: true);
        }
        catch (Exception excepcion) when (excepcion is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(excepcion,
                "No se pudo mover {ArchivoPdf} a {CarpetaProcesados} (lote {LoteId}); la fila queda Enviado.",
                nombrePdf, carpetaProcesados, lote.Id);
        }
    }

    private static async Task CerrarAsync(BddEquisignerContext db, LoteFirmaMasivaEntidad lote)
    {
        var ahora = FechaEcuador.Ahora;
        lote.Enviados = lote.Detalles.Count(d => d.Estado == EstadoEnvioDetalle.Enviado);
        lote.Errores = lote.Detalles.Count(d => d.Estado == EstadoEnvioDetalle.Error);
        lote.Estado = lote.Errores > 0
            ? EstadoLoteFirmaMasiva.TerminadoConErrores
            : EstadoLoteFirmaMasiva.Terminado;
        lote.EnProceso = false;
        lote.FechaFinProceso = ahora;
        lote.FechaModificacion = ahora;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Libera el lote tras una falla fuera del recorrido de filas, con un contexto nuevo porque el anterior puede
    /// haber quedado inconsistente. Las filas Pendiente no se cambian (para reanudarlas) y cuentan en Errores.
    /// </summary>
    private async Task LiberarLoteInterrumpidoAsync(Guid loteId)
    {
        try
        {
            await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
            var lote = await db.LotesFirmaMasiva.FirstOrDefaultAsync(l => l.Id == loteId);
            if (lote is null)
                return;

            var conteos = await db.LotesFirmaMasivaDetalle
                .Where(d => d.LoteId == loteId)
                .GroupBy(d => d.Estado)
                .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
                .ToListAsync();
            int Contar(EstadoEnvioDetalle estado) => conteos.FirstOrDefault(c => c.Estado == estado)?.Cantidad ?? 0;

            var ahora = FechaEcuador.Ahora;
            lote.Enviados = Contar(EstadoEnvioDetalle.Enviado);
            lote.Errores = Contar(EstadoEnvioDetalle.Error) + Contar(EstadoEnvioDetalle.Pendiente);
            lote.Estado = EstadoLoteFirmaMasiva.TerminadoConErrores;
            lote.EnProceso = false;
            lote.FechaFinProceso = ahora;
            lote.FechaModificacion = ahora;
            await db.SaveChangesAsync();
        }
        catch (Exception excepcion)
        {
            logger.LogError(excepcion, "No se pudo liberar el lote de Firma Masiva {LoteId} tras la falla.", loteId);
        }
    }

    private static string ObtenerMensaje(Exception excepcion)
    {
        var mensaje = excepcion is ValidacionAppException validacion && validacion.Errores.Count > 0
            ? string.Join("; ", validacion.Errores)
            : excepcion.Message;
        return mensaje.Length <= MaxLongitudError ? mensaje : mensaje[..MaxLongitudError];
    }
}
