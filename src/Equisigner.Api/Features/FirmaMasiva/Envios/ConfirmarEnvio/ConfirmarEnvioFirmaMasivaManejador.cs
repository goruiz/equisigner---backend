using FluentValidation;
using Hangfire;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Features.FirmaMasiva.Envios.Procesar;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;

/// <summary>
/// Confirma el envío de una carga validada: vuelve a validar, guarda un lote EnCola con sus filas Listo
/// y encola su procesamiento en Hangfire.
/// </summary>
public sealed class ConfirmarEnvioFirmaMasivaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva,
    ValidarCargaFirmaMasivaManejador validarCarga,
    IValidator<ConfirmarEnvioFirmaMasivaSolicitudDto> validador,
    IBackgroundJobClient backgroundJobClient,
    ILogger<ConfirmarEnvioFirmaMasivaManejador> logger)
{
    private const string MensajeEnvioEnProceso =
        "Ya hay un envío en proceso para este tipo de documento. Espere a que termine.";

    /// <summary>
    /// Crea el lote o, si la clave de idempotencia ya existe, devuelve el lote creado antes.
    /// </summary>
    public async Task<ConfirmarEnvioFirmaMasivaRespuestaDto> EjecutarAsync(
        ConfirmarEnvioFirmaMasivaSolicitudDto solicitud,
        string? usuarioEmail,
        Guid usuarioId)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var existente = await BuscarPorClaveAsync(db, solicitud.ClaveIdempotencia);
        if (existente is not null)
            return existente;

        var rutaEntrada = await configuracionFirmaMasiva.ObtenerRutaEntradaAsync(solicitud.EntidadId);
        var entidad = await db.EntidadesFirma
            .AsNoTracking()
            .Where(e => e.Id == solicitud.EntidadId && !e.EsEliminado)
            .Select(e => new { e.IdLegacy })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException("EntidadFirma", solicitud.EntidadId);
        if (entidad.IdLegacy is null)
        {
            throw new ValidacionAppException(
                "El tipo de documento no tiene identificador legacy; no se puede enviar");
        }

        var validacion = await validarCarga.EjecutarAsync(solicitud.EntidadId, solicitud.Archivo);
        var listos = validacion.Filas
            .Where(fila => fila.Estado == EstadoFilaCarga.Listo)
            .ToList();
        if (listos.Count == 0)
            throw new ValidacionAppException("No hay documentos listos para enviar");
        if (listos.Count != solicitud.ListosEsperados)
        {
            throw new ValidacionAppException(
                $"La carpeta o el Excel cambiaron desde la validación (antes {solicitud.ListosEsperados} listos, ahora {listos.Count}). Vuelva a validar.");
        }

        var hayEnProceso = await db.LotesFirmaMasiva
            .AsNoTracking()
            .AnyAsync(lote => lote.EntidadId == solicitud.EntidadId && lote.EnProceso && !lote.EsEliminado);
        if (hayEnProceso)
            throw new ReglaNegocioException(MensajeEnvioEnProceso);

        var ahora = FechaEcuador.Ahora;
        var nuevoLote = new LoteFirmaMasivaEntidad
        {
            Id = Guid.NewGuid(),
            EntidadId = solicitud.EntidadId,
            Descripcion = solicitud.Descripcion!.Trim(),
            NombreArchivoExcel = Recortar(Path.GetFileName(solicitud.Archivo!.FileName), 260),
            RutaEntrada = rutaEntrada,
            ClaveIdempotencia = solicitud.ClaveIdempotencia,
            Estado = EstadoLoteFirmaMasiva.EnCola,
            EnProceso = true,
            TotalDocumentos = listos.Count,
            Enviados = 0,
            Errores = 0,
            UsuarioEmail = string.IsNullOrWhiteSpace(usuarioEmail) ? null : Recortar(usuarioEmail.Trim(), 200),
            FechaCreacion = ahora,
            CreadoPor = usuarioId,
            Detalles = listos.Select(fila => new LoteFirmaMasivaDetalleEntidad
            {
                Id = Guid.NewGuid(),
                FilaExcel = fila.Fila,
                Identificacion = fila.Identificacion!,
                Nombres = fila.Nombres!,
                Correo = fila.Correo!,
                Celular = fila.Celular!,
                CorreoCopia = fila.CorreoCopia,
                Codigo = fila.Codigo,
                ArchivoPdf = fila.ArchivoPdf!,
                Estado = EstadoEnvioDetalle.Pendiente,
                FechaCreacion = ahora,
                CreadoPor = usuarioId
            }).ToList()
        };

        await using var transaccion = await db.Database.BeginTransactionAsync();
        try
        {
            db.LotesFirmaMasiva.Add(nuevoLote);
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (DbUpdateException excepcion) when (EsViolacionIndiceUnico(excepcion, LoteFirmaMasivaEntidad.IndiceEntidadEnProceso))
        {
            await transaccion.RollbackAsync();
            throw new ReglaNegocioException(MensajeEnvioEnProceso);
        }
        catch (DbUpdateException excepcion) when (EsViolacionIndiceUnico(excepcion, LoteFirmaMasivaEntidad.IndiceClaveIdempotencia))
        {
            // Otra petición con la misma clave guardó el lote primero.
            await transaccion.RollbackAsync();
            db.ChangeTracker.Clear();
            var loteExistente = await BuscarPorClaveAsync(db, solicitud.ClaveIdempotencia);
            if (loteExistente is null)
                throw;

            return loteExistente;
        }
        catch
        {
            await transaccion.RollbackAsync();
            throw;
        }

        await EncolarProcesamientoAsync(db, nuevoLote);

        return new ConfirmarEnvioFirmaMasivaRespuestaDto
        {
            LoteId = nuevoLote.Id,
            Estado = nuevoLote.Estado,
            TotalDocumentos = nuevoLote.TotalDocumentos
        };
    }

    /// <summary>
    /// Encola el procesamiento después del commit (el trabajo debe encontrar el lote guardado). Si no se puede
    /// encolar, cierra el lote con sus filas en Error para liberar el bloqueo de la entidad.
    /// </summary>
    private async Task EncolarProcesamientoAsync(BddEquisignerContext db, LoteFirmaMasivaEntidad lote)
    {
        string jobId;
        try
        {
            jobId = backgroundJobClient.Enqueue<ProcesarLoteFirmaMasivaTrabajo>(trabajo => trabajo.EjecutarAsync(lote.Id));
        }
        catch (Exception excepcion)
        {
            logger.LogError(excepcion, "No se pudo encolar el lote de Firma Masiva {LoteId}.", lote.Id);
            var ahora = FechaEcuador.Ahora;
            foreach (var detalle in lote.Detalles)
            {
                detalle.Estado = EstadoEnvioDetalle.Error;
                detalle.Error = "No se pudo encolar el envío";
                detalle.FechaModificacion = ahora;
            }
            lote.Estado = EstadoLoteFirmaMasiva.TerminadoConErrores;
            lote.EnProceso = false;
            lote.Errores = lote.Detalles.Count;
            lote.FechaFinProceso = ahora;
            lote.FechaModificacion = ahora;
            await db.SaveChangesAsync();
            throw new ReglaNegocioException("No se pudo iniciar el envío. Intente nuevamente.");
        }

        // El trabajo ya está encolado: si no se puede guardar el id, el envío sigue y solo se registra.
        try
        {
            lote.HangfireJobId = jobId;
            lote.FechaModificacion = FechaEcuador.Ahora;
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException excepcion)
        {
            logger.LogWarning(excepcion,
                "No se pudo guardar el HangfireJobId {JobId} del lote de Firma Masiva {LoteId}.", jobId, lote.Id);
        }
    }

    private static Task<ConfirmarEnvioFirmaMasivaRespuestaDto?> BuscarPorClaveAsync(
        BddEquisignerContext db,
        Guid claveIdempotencia)
    {
        return db.LotesFirmaMasiva
            .AsNoTracking()
            .Where(lote => lote.ClaveIdempotencia == claveIdempotencia)
            .Select(lote => new ConfirmarEnvioFirmaMasivaRespuestaDto
            {
                LoteId = lote.Id,
                Estado = lote.Estado,
                TotalDocumentos = lote.TotalDocumentos
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// SQL Server informa la violación de un índice único con el error 2601 (índice) o 2627 (restricción).
    /// </summary>
    private static bool EsViolacionIndiceUnico(DbUpdateException excepcion, string nombreIndice)
    {
        return excepcion.InnerException is SqlException { Number: 2601 or 2627 } sqlException
            && sqlException.Message.Contains(nombreIndice, StringComparison.OrdinalIgnoreCase);
    }

    private static string Recortar(string valor, int maximo) =>
        valor.Length <= maximo ? valor : valor[..maximo];
}
