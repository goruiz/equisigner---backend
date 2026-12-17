using Equisigner.Core.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Equivalente al legacy <c>SolicitudDetalle.GenerarMasivo</c> / <c>SolicitudDetalle.Generar</c>
/// (Modelos/SolicitudDetalle.cs): cada elemento del lote se persiste como un registro de
/// SolicitudDetalle (con sus documentos asociados por SolicitudDetalleId), sin abortar el lote
/// completo ante el fallo de un elemento.
/// </summary>
public class CrearSolicitudMasivaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IUsuarioActual usuarioActual,
    SincronizarClienteDesdeMicroservicioManejador sincronizarClienteManejador,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador,
    ILogger<CrearSolicitudMasivaManejador> logger,
    IAlmacenDocumentos almacenDocumentos)
{
    private const int MaxConcurrencia = 5;
    private const int MaxArchivos = 10;
    private const string IdentificadorCredencialFirmaSimpleMasivo = "EQUISIGNERFIRMASIMPLEMASIVO";
    private const string IdentificadorPlantillaNotificantes = "PLANTILLACORREOELECTRONICONOTIFICANTES";

    public async Task<CrearSolicitudMasivaRespuestaDto> EjecutarAsync(CrearSolicitudMasivaSolicitudDto solicitud)
    {
        using var semaforo = new SemaphoreSlim(MaxConcurrencia);

        var tareas = solicitud.Solicitudes.Select(async item =>
        {
            await semaforo.WaitAsync();
            try
            {
                var respuesta = await CrearDetalleAsync(item);
                return new CrearSolicitudMasivaItemResultadoDto
                {
                    Identificacion = item.Identificacion,
                    Exitoso = true,
                    Solicitud = respuesta,
                    Mensaje = "Éxito"
                };
            }
            catch (Exception ex)
            {
                return new CrearSolicitudMasivaItemResultadoDto
                {
                    Identificacion = item.Identificacion,
                    Exitoso = false,
                    Mensaje = ex.Message
                };
            }
            finally
            {
                semaforo.Release();
            }
        });

        var resultados = (await Task.WhenAll(tareas)).ToList();

        return new CrearSolicitudMasivaRespuestaDto
        {
            Exitosos = resultados.Count(r => r.Exitoso),
            Fallidos = resultados.Count(r => !r.Exitoso),
            Resultados = resultados
        };
    }

    private async Task<CrearSolicitudMasivaDetalleRespuestaDto> CrearDetalleAsync(CrearSolicitudMasivaItemSolicitudDto item)
    {
        var identificacion = item.Identificacion?.Trim() ?? string.Empty;
        if (identificacion.Length == 0)
            throw new ValidacionAppException("El número de identificación no puede ser vacío");
        if (identificacion.Length > 20)
            throw new ValidacionAppException("El número de identificación supera el máximo permitido (20 caracteres)");
        if (item.Archivo.Count == 0)
            throw new ValidacionAppException("Debe enviar al menos un archivo");
        if (item.Archivo.Count > MaxArchivos)
            throw new ValidacionAppException($"La cantidad de archivos supera el máximo permitido ({MaxArchivos} archivos)");

        var invalidos = string.Concat(item.Archivo
            .Select((a, i) => EsPdf(a) ? string.Empty : $"[Archivo {i + 1} no válido] "));
        if (invalidos.Length > 0)
            throw new ValidacionAppException(invalidos);

        var usuarioId = usuarioActual.ObtenerId();

        await sincronizarClienteManejador.EjecutarAsync(new SincronizarClienteDesdeMicroservicioSolicitudDto
        {
            Identificacion = item.Identificacion,
            Cliente = item.Cliente
        });

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await (item.EntidadGuid.HasValue
                ? dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.Id == item.EntidadGuid.Value)
                : dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.IdLegacy == item.Entidad))
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        if (item.SolicitudId.HasValue
            && !await dbContext.Solicitudes.AnyAsync(s => s.Id == item.SolicitudId.Value))
            throw new NotFoundAppException("No se encontro la solicitud padre especificada.");

        var estadoGuardadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Guardado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (estadoGuardadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Guardado' no encontrado en la correlacion de estados.");

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialFirmaSimpleMasivo)
            ?? throw new NotFoundAppException($"No se encontro la credencial '{IdentificadorCredencialFirmaSimpleMasivo}'.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync();
        var rutasEscritas = new List<string>();
        try
        {
            var fechaIngreso = FechaEcuador.Ahora;
            var guid = Guid.NewGuid();

            var detalle = new SolicitudDetalleEntidad
            {
                Id = guid,
                EstadoId = estadoGuardadoId,
                SolicitudId = item.SolicitudId,
                IdDependiente = guid,
                Identificacion = item.Identificacion,
                Email = item.Email,
                EmailNotificantes = item.EmailNotificantes,
                Celular = item.Celular,
                FechaIngreso = fechaIngreso,
                FechaVigencia = fechaIngreso.AddMonths(entidad.MesesVigencia),
                IngresoGestorDocumental = 0,
                SignUuid = string.Empty,
                DocId = string.Empty,
                UrlFirma = (credencial.Url ?? string.Empty) + guid,
                MotivoRechazo = string.Empty,
                SolicitudValida = 0,
                Orden = item.Orden,
                Usuario = item.Usuario
            };

            dbContext.SolicitudesDetalle.Add(detalle);

            var fecha = fechaIngreso.ToString("yyyyMMddhhmmss");
            var contador = 0;
            foreach (var archivoOriginal in item.Archivo)
            {
                contador++;
                // Legacy GenerarMasivo: la pagina en blanco (para estampar las firmas) solo se agrega al primer documento.
                var archivo = contador == 1 ? AgregarPaginaEnBlanco(archivoOriginal) : archivoOriginal;
                var documento = new DocumentoEntidad
                {
                    Id = Guid.NewGuid(),
                    SolicitudDetalleId = detalle.Id,
                    Nombre = $"{detalle.Identificacion} - {entidad.Descripcion.ToUpperInvariant()} - {fecha}{contador}",
                    Extension = ".pdf",
                    Tipo = "application/pdf",
                    FechaCreacion = fechaIngreso,
                    CreadoPor = usuarioId
                };
                rutasEscritas.Add(await documento.GuardarContenidoAsync(almacenDocumentos, detalle.Id, archivo));
                dbContext.Documentos.Add(documento);
            }

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            // Equivalente a "if (EnvioLink.Equals(1) && Orden.Equals(1))" del legacy.
            if (item.EnvioLink == 1 && item.Orden == 1)
                await NotificarAsync(detalle, entidad.Id);

            return new CrearSolicitudMasivaDetalleRespuestaDto
            {
                Id = detalle.Id,
                SolicitudId = detalle.SolicitudId,
                EstadoId = detalle.EstadoId,
                IdDependiente = detalle.IdDependiente,
                Identificacion = detalle.Identificacion,
                Celular = detalle.Celular,
                Email = detalle.Email,
                FechaIngreso = detalle.FechaIngreso,
                FechaVigencia = detalle.FechaVigencia,
                UrlFirma = detalle.UrlFirma,
                EmailNotificantes = detalle.EmailNotificantes,
                Orden = detalle.Orden,
                Usuario = detalle.Usuario
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            await almacenDocumentos.EliminarSilenciosoAsync(rutasEscritas);
            throw;
        }
    }

    private async Task NotificarAsync(SolicitudDetalleEntidad detalle, Guid entidadId)
    {
        try
        {
            await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
            {
                SolicitudId = detalle.Id,
                EntidadId = entidadId,
                Identificacion = detalle.Identificacion ?? string.Empty,
                Email = detalle.Email ?? string.Empty,
                UrlFirma = detalle.UrlFirma ?? string.Empty
            });

            var notificantes = detalle.EmailNotificantes?.Trim().Replace(",", string.Empty) ?? string.Empty;
            if (notificantes.Length > 0)
            {
                await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
                {
                    SolicitudId = detalle.Id,
                    EntidadId = entidadId,
                    Identificacion = detalle.Identificacion ?? string.Empty,
                    Email = detalle.EmailNotificantes!,
                    UrlFirma = detalle.UrlFirma ?? string.Empty,
                    IdentificadorPlantilla = IdentificadorPlantillaNotificantes
                });
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al enviar la notificacion del detalle de solicitud {SolicitudDetalleId}.", detalle.Id);
        }
    }

    private static byte[] AgregarPaginaEnBlanco(byte[] pdf)
    {
        using var salida = new MemoryStream();
        using (var documento = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(pdf), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Modify))
        {
            documento.AddPage();
            documento.Save(salida, false);
        }
        return salida.ToArray();
    }

    private static bool EsPdf(byte[] datos) =>
        datos.Length >= 4 && datos[0] == '%' && datos[1] == 'P' && datos[2] == 'D' && datos[3] == 'F';
}
