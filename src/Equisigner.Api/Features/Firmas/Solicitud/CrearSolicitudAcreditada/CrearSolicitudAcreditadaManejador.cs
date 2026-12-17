using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;

/// <summary>
/// Equivalente al legacy <c>Solicitud.GenerarAcreditada</c> (Modelos/Solicitud.cs): genera una
/// solicitud de firma certificada (acreditada/biometrica) delegando la creacion en ECLISOFT
/// Onboarding (equivalente a <c>Firma.CrearSolicitudOnboarding</c> / <c>SolicitudREST.PostFormDataFileOnboarding</c>
/// del legacy), en lugar del flujo estandar de ECLISOFT.
/// </summary>
public class CrearSolicitudAcreditadaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearSolicitudAcreditadaSolicitudDto> validador,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IEclisoftClient eclisoftClient,
    SincronizarClienteDesdeMicroservicioManejador sincronizarClienteManejador,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador,
    ILogger<CrearSolicitudAcreditadaManejador> logger,
    Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos)
{
    private const string IdentificadorAutenticacionOnboarding = "ECLISOFTAUTENTICACIONONBOARDING";
    private const string IdentificadorGenerarFirmaOnboarding = "ECLISOFTGENERARFIRMAONBOARDING";

    public async Task<CrearSolicitudAcreditadaRespuestaDto> EjecutarAsync(CrearSolicitudAcreditadaSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        // Equivalente a modeloCliente.ConsultaMicroservicio(...) del legacy: se ejecuta fuera de
        // la transaccion de Solicitud/Documento, ya que administra su propio DbContext.
        await sincronizarClienteManejador.EjecutarAsync(new SincronizarClienteDesdeMicroservicioSolicitudDto
        {
            Identificacion = solicitud.Identificacion
        });

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.IdLegacy == solicitud.EntidadId, cancellationToken)
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion, cancellationToken);

        // Equivalente a Firma.AutenticarOnboarding() del legacy.
        var credencialAutenticacion = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorAutenticacionOnboarding, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorAutenticacionOnboarding}' en el catalogo.");

        var autenticacion = await eclisoftClient.AutenticarAsync(
            credencialAutenticacion.Url ?? string.Empty,
            credencialAutenticacion.Usuario ?? string.Empty,
            credencialAutenticacion.Contrasena ?? string.Empty,
            cancellationToken);

        if (!autenticacion.Exitoso || string.IsNullOrEmpty(autenticacion.Datos?.IdToken))
            throw new ReglaNegocioException($"Fallo la autenticacion Onboarding en ECLISOFT: {autenticacion.Mensaje}");

        var token = autenticacion.Datos.IdToken;

        // Equivalente a Firma.CrearSolicitudOnboarding(...) / SolicitudREST.PostFormDataFileOnboarding
        // del legacy: sube el documento y los datos del cliente en una sola llamada.
        var credencialGenerarFirma = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorGenerarFirmaOnboarding, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorGenerarFirmaOnboarding}' en el catalogo.");

        var clienteOnboarding = new EclisoftOnboardingClienteDto
        {
            Nombres = cliente?.Nombres,
            ApellidoPaterno = cliente?.ApellidoPaterno,
            ApellidoMaterno = cliente?.ApellidoMaterno,
            Provincia = cliente?.Provincia,
            Ciudad = cliente?.Ciudad,
            Direccion = cliente?.Direccion,
            Celular = solicitud.Celular,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email
        };

        var subidaOnboarding = await eclisoftClient.SubirDocumentoOnboardingAsync(
            credencialGenerarFirma.Url ?? string.Empty,
            token,
            entidad.Descripcion,
            clienteOnboarding,
            solicitud.Archivo.Archivo,
            cancellationToken);

        if (!subidaOnboarding.Exitoso || subidaOnboarding.Datos is null || !subidaOnboarding.Datos.Resultado)
            throw new ReglaNegocioException($"Fallo la generacion de la solicitud Onboarding en ECLISOFT: {subidaOnboarding.Mensaje ?? subidaOnboarding.Datos?.Detalle}");

        var estadoEnviadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Enviado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (estadoEnviadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Enviado' no encontrado en la correlacion de estados.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var rutasEscritas = new List<string>();

        try
        {
            var fechaIngreso = FechaEcuador.Ahora;

            var nuevaSolicitud = new SolicitudEntidad
            {
                Id = Guid.NewGuid(),
                EstadoId = estadoEnviadoId,
                EntidadId = entidad.Id,
                Codigo = solicitud.Codigo,
                Identificacion = solicitud.Identificacion,
                Celular = solicitud.Celular,
                Email = solicitud.Email,
                FechaIngreso = fechaIngreso,
                FechaVigencia = fechaIngreso.AddMonths(entidad.MesesVigencia),
                SignUuid = Guid.NewGuid().ToString("N"),
                DocId = subidaOnboarding.Datos.RequestId,
                UrlFirma = subidaOnboarding.Datos.Url,
                EmailNotificantes = solicitud.EmailNotificantes
            };
            nuevaSolicitud.IdDependiente = nuevaSolicitud.Id;

            dbContext.Solicitudes.Add(nuevaSolicitud);

            var documentoNuevo = new DocumentoEntidad
            {
                Id = Guid.NewGuid(),
                SolicitudId = nuevaSolicitud.Id,
                Nombre = nuevaSolicitud.Id.ToString(),
                Extension = solicitud.Archivo.Extension,
                Tipo = solicitud.Archivo.Tipo,
                FechaCreacion = fechaIngreso
            };
            rutasEscritas.Add(await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.GuardarContenidoAsync(documentoNuevo, almacenDocumentos, nuevaSolicitud.Id, solicitud.Archivo.Archivo, cancellationToken));
            dbContext.Documentos.Add(documentoNuevo);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            // Equivalente a Notificaciones.EnviarCorreoElectronico(tipo: 1) del legacy cuando
            // GenerarFirma.EnvioLink == 1: best-effort, no interrumpe la creacion.
            if (solicitud.EnvioLink == 1)
            {
                try
                {
                    await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
                    {
                        SolicitudId = nuevaSolicitud.Id,
                        EntidadId = nuevaSolicitud.EntidadId,
                        Identificacion = nuevaSolicitud.Identificacion,
                        Email = nuevaSolicitud.Email,
                        EmailNotificantes = nuevaSolicitud.EmailNotificantes,
                        Codigo = nuevaSolicitud.Codigo,
                        UrlFirma = nuevaSolicitud.UrlFirma ?? string.Empty
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error al enviar la notificacion de la solicitud acreditada {SolicitudId}.", nuevaSolicitud.Id);
                }
            }

            return new CrearSolicitudAcreditadaRespuestaDto
            {
                Id = nuevaSolicitud.Id,
                Identificacion = nuevaSolicitud.Identificacion,
                UrlFirma = nuevaSolicitud.UrlFirma,
                RequestId = subidaOnboarding.Datos.RequestId
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync(cancellationToken);
            await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.EliminarSilenciosoAsync(almacenDocumentos, rutasEscritas);
            throw;
        }
    }
}
