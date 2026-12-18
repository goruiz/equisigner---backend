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
/// Equivalente al metodo legacy <c>Solicitud.Generar</c> (Modelos/Solicitud.cs): genera una
/// nueva solicitud de firma electronica, calculando la FechaVigencia a partir de
/// <c>EntidadFirmaEntidad.MesesVigencia</c> y asociando los documentos recibidos.
///
/// Incluye la orquestacion completa: sincronizacion del cliente con el microservicio externo
/// (equivalente a <c>modeloCliente.ConsultaMicroservicio</c>, fuera de la transaccion de
/// Solicitud/Documento), generacion de PDF cuando se recibe HTML para cualquier entidad
/// (equivalente a <c>modeloHtmlToPDF.ConvertirInterno</c>), notificacion por correo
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
    /// Equivalente a modeloCatalogoCredenciales.Buscar("EQUISIGNERFIRMASIMPLE") del legacy: la
    /// credencial almacena en <c>Url</c> el dominio base sobre el cual se concatena el Id de la
    /// Solicitud para construir el enlace de firma (<c>UrlFirma</c>).
    /// </summary>
    private const string IdentificadorCredencialFirmaSimple = "EQUISIGNERFIRMASIMPLE";

    /// <summary>
    /// Equivalente a Notificaciones.EnviarCorreoElectronico(tipo: 6) del legacy: plantilla usada
    /// para el correo enviado a los EmailNotificantes (distinta de la plantilla del cliente).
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

        // Equivalente a modeloCliente.ConsultaMicroservicio(...) del legacy: se ejecuta fuera de
        // la transaccion de Solicitud/Documento, ya que administra su propio DbContext.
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

        var entidad = await (solicitud.EntidadGuid.HasValue
                ? dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.Id == solicitud.EntidadGuid.Value)
                : dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.IdLegacy == solicitud.Entidad))
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        Guid? subEntidadId = null;
        if (solicitud.SubEntidad.HasValue)
        {
            subEntidadId = await dbContext.EntidadesFirma
                .Where(e => e.IdLegacy == solicitud.SubEntidad.Value)
                .Select(e => (Guid?)e.Id)
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("No se encontro la sub-entidad de firma especificada.");
        }

        // Equivalente a Constantes.Estados.Guardado / Constantes.Tipo.Normal del legacy: en
        // Solicitud.Generar() estos valores nunca los decide el llamador, se fijan siempre.
        var estadoGuardadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Guardado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (estadoGuardadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Guardado' no encontrado en la correlacion de estados.");

        var tipoNormalId = await dbContext.Tipos
            .Where(t => t.IdLegacy == ConstantesLegacy.Tipo.Normal)
            .Select(t => t.Id)
            .FirstOrDefaultAsync();

        if (tipoNormalId == Guid.Empty)
            throw new NotFoundAppException("Tipo 'Normal' no encontrado en la correlacion de tipos.");

        // Equivalente a modeloCatalogoCredenciales.Buscar("EQUISIGNERFIRMASIMPLE") del legacy.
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
                SubEntidadId = subEntidadId,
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
                // Con Firma:UrlBasePaginaFirma configurada el enlace apunta a la pagina publica de firma; sin ella, comportamiento heredado.
                UrlFirma = Equisigner.Features.Firmas.FirmaPublica.ConstructorUrlFirma.Construir(credencialFirmaSimple.Url, opcionesFirma?.Value.UrlBasePaginaFirma, guid),
                MotivoRechazo = string.Empty,
                SolicitudValida = 0,
                // Equivalente a "generarFirma.EmailNotificantes.Replace("\n","").Replace("\r","").Trim()" del legacy.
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

            // Equivalente a "if (generarFirma.EnvioLink.Equals(1))" del legacy: la notificacion
            // solo se envia cuando el llamador lo solicita explicitamente.
            if (solicitud.EnvioLink == 1)
            {
                // Equivalente a Notificaciones.EnviarCorreoElectronico(tipo: 1) del legacy: correo
                // al cliente, best-effort.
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

                // Equivalente a Notificaciones.EnviarCorreoElectronico(tipo: 6) del legacy: correo
                // a los notificantes, solo si el campo no quedo vacio tras la sanitizacion.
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

            // El legacy (modeloRedireccion.Enviar) tambien enviaba la redireccion HTTP simple con resultado "Enviado" al crear;
            // esa llamada esta deshabilitada desde la migracion: solo se despacha el evento hacia los CRM (abajo).

            // Equivalente a modeloRedireccion.Solicitar(...) del legacy: despacha el evento hacia
            // los sub-sistemas CRM configurados en Aplicacion.Metodos, en modo best-effort.
            try
            {
                await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, ConstantesLegacy.Estados.Enviado);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al despachar la redireccion CRM de la solicitud {SolicitudId}.", nuevaSolicitud.Id);
            }

            // Equivalente a "if (entidad.Id.Equals(Constantes.Entidad.Fianzas)) modeloRedireccion.NotificarGarantes(...)"
            // del legacy: best-effort.
            if (entidad.IdLegacy == ConstantesLegacy.Entidad.Fianzas)
            {
                await enviarNotificacionCrmEventosManejador.NotificarGarantesAsync(solicitud.Identificacion);
            }

            return new CrearSolicitudRespuestaDto
            {
                Id = nuevaSolicitud.Id,
                EstadoId = nuevaSolicitud.EstadoId,
                EntidadId = nuevaSolicitud.EntidadId,
                SubEntidadId = nuevaSolicitud.SubEntidadId,
                TipoId = nuevaSolicitud.TipoId,
                Usuario = nuevaSolicitud.Usuario,
                IdDependiente = nuevaSolicitud.IdDependiente,
                Codigo = nuevaSolicitud.Codigo,
                Identificacion = nuevaSolicitud.Identificacion,
                Celular = nuevaSolicitud.Celular,
                Email = nuevaSolicitud.Email,
                FechaIngreso = nuevaSolicitud.FechaIngreso,
                FechaVigencia = nuevaSolicitud.FechaVigencia,
                IngresoGestorDocumental = nuevaSolicitud.IngresoGestorDocumental,
                DescripcionIngresoGestorDocumental = nuevaSolicitud.DescripcionIngresoGestorDocumental,
                SignUuid = nuevaSolicitud.SignUuid,
                DocId = nuevaSolicitud.DocId,
                UrlFirma = nuevaSolicitud.UrlFirma,
                MotivoRechazo = nuevaSolicitud.MotivoRechazo,
                SolicitudValida = nuevaSolicitud.SolicitudValida,
                EmailNotificantes = nuevaSolicitud.EmailNotificantes,
                Pagina = nuevaSolicitud.Pagina,
                FirmarP12 = nuevaSolicitud.FirmarP12,
                FirmanteFirmarP12 = nuevaSolicitud.FirmanteFirmarP12
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            await almacenDocumentos.EliminarSilenciosoAsync(rutasEscritas);
            throw;
        }
    }
}
