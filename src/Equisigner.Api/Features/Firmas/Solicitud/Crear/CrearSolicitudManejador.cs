using Equisigner.Core.Seguridad;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarNotificacionCrmEventos;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Features.Firmas.Solicitud.Crear.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>
/// Genera una nueva solicitud de firma electronica, calculando la FechaVigencia a partir de
/// <c>EntidadFirmaEntidad.MesesVigencia</c> y asociando los documentos recibidos.
///
/// Incluye la orquestacion completa: sincronizacion del cliente con el microservicio externo
/// (fuera de la transaccion de Solicitud/Documento), generacion de PDF cuando se recibe HTML para cualquier entidad
/// notificacion por correo
/// electronico, redireccion HTTP simple y despacho hacia los sub-sistemas CRM configurados en
/// Aplicacion.Metodos, estos ultimos tres en modo best-effort.
/// </summary>
public class CrearSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearSolicitudSolicitudDto> validador,
    IUsuarioActual usuarioActual,
    SincronizarClienteDesdeMicroservicioManejador sincronizarClienteManejador,
    IHtmlToPdfClient htmlToPdfClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador,
    EnviarRedireccionCrmManejador enviarRedireccionCrmManejador,
    EnviarNotificacionCrmEventosManejador enviarNotificacionCrmEventosManejador,
    ILogger<CrearSolicitudManejador> logger,
    IAlmacenDocumentos almacenDocumentos,
    Microsoft.Extensions.Options.IOptions<Equisigner.Features.Firmas.FirmaPublica.FirmaPublicaOpciones>? opcionesFirma = null)
{
    /// <summary>
    /// La credencial almacena en <c>Url</c> el dominio base sobre el cual se concatena el Id de la
    /// Solicitud para construir el enlace de firma (<c>UrlFirma</c>).
    /// </summary>
    private const string IdentificadorCredencialFirmaSimple = "EQUISIGNERFIRMASIMPLE";

    /// <summary>
    /// Plantilla usada para el correo enviado a los EmailNotificantes (distinta de la plantilla del cliente).
    /// </summary>
    private const string IdentificadorPlantillaNotificantes = "PLANTILLACORREOELECTRONICONOTIFICANTES";

    /// <summary>Valida los documentos y genera una solicitud de firma con sus PDF asociados.</summary>
    public async Task<CrearSolicitudRespuestaDto> EjecutarAsync(CrearSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var archivosDocumento = solicitud.Archivo ?? [];
        if (!string.IsNullOrWhiteSpace(solicitud.ArchivoFormulario))
        {
            var pdfBase64 = await htmlToPdfClient.ConvertirAsync(solicitud.ArchivoFormulario);
            if (string.IsNullOrWhiteSpace(pdfBase64))
                throw new ReglaNegocioException("La conversion del formulario no genero un PDF valido.");

            byte[] pdfFormulario;
            try
            {
                pdfFormulario = Convert.FromBase64String(pdfBase64);
            }
            catch (FormatException excepcion)
            {
                logger.LogError(excepcion, "La conversion del formulario devolvio un Base64 invalido.");
                throw new ReglaNegocioException("La conversion del formulario devolvio un Base64 invalido.");
            }

            if (!CrearSolicitudValidador.EsPdfValido(pdfFormulario))
                throw new ReglaNegocioException("La conversion del formulario no genero un PDF valido.");

            // El formulario reemplaza los PDF recibidos, sin modificar el DTO del llamador.
            archivosDocumento = [pdfFormulario];
        }

        var usuarioId = usuarioActual.ObtenerId();

        // Se ejecuta fuera de la transaccion de Solicitud/Documento, ya que administra su propio DbContext.
        await sincronizarClienteManejador.EjecutarAsync(new SincronizarClienteDesdeMicroservicioSolicitudDto
        {
            Identificacion = solicitud.Identificacion,
            Cliente = solicitud.Cliente is null ? null : new Cliente.EditarCliente.EditarClienteSolicitudDto
            {
                Identificacion = solicitud.Identificacion,
                Nombres = solicitud.Cliente.Nombres,
                ApellidoPaterno = solicitud.Cliente.ApellidoPaterno,
                ApellidoMaterno = solicitud.Cliente.ApellidoMaterno,
                Provincia = solicitud.Cliente.Provincia,
                Ciudad = solicitud.Cliente.Ciudad,
                Direccion = solicitud.Cliente.Direccion
            }
        });

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.Id == solicitud.EntidadId)
            ?? throw new NotFoundAppException("No se encontro la entidad de firma especificada.");

        if (solicitud.SubEntidadId.HasValue
            && !await dbContext.EntidadesFirma.AnyAsync(e => e.Id == solicitud.SubEntidadId.Value))
            throw new NotFoundAppException("No se encontro la sub-entidad de firma especificada.");

        // El estado y el tipo no los decide el llamador: toda solicitud nueva es Guardado/Normal.
        var estadoGuardadoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Guardado);
        var tipoNormalId = await dbContext.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.Normal);

        var credencialFirmaSimple = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialFirmaSimple)
            ?? throw new NotFoundAppException($"No se encontro la credencial '{IdentificadorCredencialFirmaSimple}'.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync();
        var rutasEscritas = new List<string>();

        try
        {
            var fechaIngreso = FechaEcuador.Ahora;
            var guid = Guid.NewGuid();
            var webhook = solicitud.WebhookConfirmacionFirma;

            var nuevaSolicitud = new SolicitudEntidad
            {
                Id = guid,
                EstadoId = estadoGuardadoId,
                EntidadId = entidad.Id,
                SubEntidadId = solicitud.SubEntidadId,
                TipoId = tipoNormalId,
                Usuario = solicitud.Usuario,
                IdDependiente = guid,
                Codigo = solicitud.Codigo,
                Identificacion = solicitud.Identificacion,
                Celular = solicitud.Celular,
                Email = solicitud.Email,
                FechaIngreso = fechaIngreso,
                FechaVigencia = fechaIngreso.AddMonths(entidad.MesesVigencia),
                IngresoGestorDocumental = 0,
                SignUuid = string.Empty,
                DocId = string.Empty,
                // Con Firma:UrlBasePaginaFirma configurada el enlace apunta a la pagina publica de firma.
                UrlFirma = Equisigner.Features.Firmas.FirmaPublica.ConstructorUrlFirma.Construir(credencialFirmaSimple.Url, opcionesFirma?.Value.UrlBasePaginaFirma, guid),
                MotivoRechazo = string.Empty,
                SolicitudValida = 0,
                EmailNotificantes = solicitud.EmailNotificantes?.Replace("\n", string.Empty).Replace("\r", string.Empty).Trim(),
                // Webhook de confirmacion de firma (Smart Insurance Hub): solo la URL, en el registro
                // Guardado. Sin webhook queda NULL.
                WebhookUrl = webhook is null ? null : WebhookConfirmacionFirmaConfiguracion.NormalizarUrl(webhook)
            };

            dbContext.Solicitudes.Add(nuevaSolicitud);

            // La configuracion del webhook (solo lo que vino en el JSON, legible) se guarda en la fila
            // "Registro" de Equisigner.WebhookEnvio, en la misma transaccion que la Solicitud.
            if (webhook is not null)
                dbContext.WebhooksEnvio.Add(WebhookEnvioEntidad.CrearRegistro(nuevaSolicitud.Id, webhook, fechaIngreso));

            var fecha = fechaIngreso.ToString("yyyyMMddhhmmss");
            var contador = 0;
            foreach (var archivo in archivosDocumento)
            {
                contador++;
                var nombreArchivo = $"{solicitud.Identificacion} - {entidad.Descripcion.ToUpperInvariant()} - {fecha}{contador}";

                var documento = new DocumentoEntidad
                {
                    Id = Guid.NewGuid(),
                    SolicitudId = nuevaSolicitud.Id,
                    Nombre = nombreArchivo,
                    Extension = ".pdf",
                    Tipo = "application/pdf",
                    FechaCreacion = fechaIngreso,
                    CreadoPor = usuarioId
                };
                rutasEscritas.Add(await documento.GuardarContenidoAsync(almacenDocumentos, nuevaSolicitud.Id, archivo));
                dbContext.Documentos.Add(documento);
            }

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            if (webhook is not null)
                logger.LogInformation("Solicitud {SolicitudId} creada con webhook de confirmacion de firma hacia {HostWebhook}.",
                    nuevaSolicitud.Id, new Uri(nuevaSolicitud.WebhookUrl).Host);

            // La notificacion solo se envia cuando el llamador lo solicita explicitamente.
            if (solicitud.EnvioLink == 1)
            {
                // Correo al cliente, best-effort.
                try
                {
                    await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
                    {
                        SolicitudId = nuevaSolicitud.Id,
                        EntidadId = nuevaSolicitud.EntidadId,
                        Identificacion = nuevaSolicitud.Identificacion,
                        Email = nuevaSolicitud.Email,
                        Codigo = nuevaSolicitud.Codigo,
                        UrlFirma = nuevaSolicitud.UrlFirma ?? string.Empty
                    });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error al enviar la notificacion de creacion de la solicitud {SolicitudId}.", nuevaSolicitud.Id);
                }

                // Correo a los notificantes, solo si el campo no quedo vacio tras la sanitizacion.
                if (!string.IsNullOrWhiteSpace(nuevaSolicitud.EmailNotificantes?.Replace(",", string.Empty)))
                {
                    try
                    {
                        await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
                        {
                            SolicitudId = nuevaSolicitud.Id,
                            EntidadId = nuevaSolicitud.EntidadId,
                            Identificacion = nuevaSolicitud.Identificacion,
                            Email = nuevaSolicitud.EmailNotificantes!,
                            Codigo = nuevaSolicitud.Codigo,
                            UrlFirma = nuevaSolicitud.UrlFirma ?? string.Empty,
                            IdentificadorPlantilla = IdentificadorPlantillaNotificantes
                        });
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error al enviar la notificacion a notificantes de la solicitud {SolicitudId}.", nuevaSolicitud.Id);
                    }
                }
            }

            // Despacha el evento hacia los sistemas CRM configurados en Aplicacion.Metodos (best-effort: nunca lanza).
            await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, CodigosCatalogo.Estados.Enviado);

            // Notificacion a garantes solo para Fianzas (best-effort).
            if (entidad.Codigo == CodigosCatalogo.Entidades.Fianzas)
                await enviarNotificacionCrmEventosManejador.NotificarGarantesAsync(solicitud.Identificacion);

            return CrearSolicitudRespuestaDto.Desde(nuevaSolicitud);
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            await almacenDocumentos.EliminarSilenciosoAsync(rutasEscritas);
            throw;
        }
    }
}
