using Equisigner.Features.Firmas.Aplicacion.ObtenerTodosAplicaciones;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.CatalogoCredenciales.Crear;
using Equisigner.Features.Firmas.CatalogoCredenciales.Editar;
using Equisigner.Features.Firmas.CatalogoCredenciales.Eliminar;
using Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerCatalogoCredencialPorId;
using Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerTodosCatalogoCredenciales;
using Equisigner.Features.Firmas.Diagnostico;
using Equisigner.Features.Firmas.Certificado.Crear;
using Equisigner.Features.Firmas.Certificado.Editar;
using Equisigner.Features.Firmas.Certificado.Eliminar;
using Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;
using Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorId;
using Equisigner.Features.Firmas.Certificado.ObtenerTodosCertificados;
using Equisigner.Features.Firmas.Cliente.EditarCliente;
using Equisigner.Features.Firmas.Cliente.Infraestructura;
using Equisigner.Features.Firmas.Cliente.ObtenerClientePorIdentificacion;
using Equisigner.Features.Firmas.Cliente.ObtenerTodosClientes;
using Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;
using Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;
using Equisigner.Features.Firmas.FirmaPublica;
using Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;
using Equisigner.Features.Firmas.Notificaciones.Correo;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.AnularSolicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;
using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Features.Firmas.Solicitud.Crear.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;
using Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;
using Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;
using Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.Documento.ObtenerDocumentosPorSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.Autenticar;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.ConsultarDocumentoFirmado;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.CrearSolicitud;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.Firmar;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.GenerarOtp;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirDocumento;
using Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirImagen;
using Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;
using Equisigner.Features.Firmas.Solicitud.FallarSolicitud;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Features.Firmas.Solicitud.PreFirmar;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;
using Equisigner.Features.Firmas.Solicitud.Reenviar;
using Equisigner.Features.Firmas.Solicitud.Reproceso.EjecutarReprocesos;
using Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;
using Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;
using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using Equisigner.Features.Firmas.SolicitudDetalle.Reenviar;
using Equisigner.Features.Firmas.Tipo.ObtenerTodosTipos;
using Equisigner.Features.Firmas.UsuarioPortal.Menu.ObtenerTodos;
using Equisigner.Features.Firmas.UsuarioPortal.Usuario.CambiarEstadoUsuarioPortal;
using Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;
using Equisigner.Features.Firmas.UsuarioPortal.Usuario.ObtenerTodos;
using Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;
using Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.AsignarMenuUsuarioPortal;
using Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.DesasignarMenuUsuarioPortal;
using Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.ObtenerPorUsuarioPortal;
using Microsoft.Extensions.Options;

namespace Equisigner.Features.Firmas;

/// <summary>
/// Registro de dependencias y de rutas del módulo Firmas (<c>/api/equisigner/...</c>).
/// </summary>
public static class FirmasModule
{
    /// <summary>Registra las opciones, los clientes de integración y los servicios del módulo Firmas.</summary>
    public static IServiceCollection AddFirmas(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<WebhookConfirmacionFirmaOpciones>()
            .Bind(configuracion.GetSection(WebhookConfirmacionFirmaOpciones.Seccion));

        services.AddOptions<FirmaPublicaOpciones>().Bind(configuracion.GetSection(FirmaPublicaOpciones.Seccion));

        services.AddScoped<ICatalogoCredencialesQueryService, CatalogoCredencialesQueryService>();
        services.AddScoped<DiagnosticoEclisoftManejador>(); // diagnóstico de la configuración de ECLISOFT (solo Development)

        // Conversión HTML a PDF (Gotenberg). El cliente nombrado se configura en AddInfraestructura.
        services.AddScoped<IHtmlToPdfClient, HtmlToPdfClient>();

        // Webhook de confirmación de firma: sin redirecciones, sin proxy y con bloqueo de IPs internas al conectar.
        // El timeout lo controla cada intento.
        services.AddHttpClient(ConexionWebhookSegura.NombreCliente, cliente => cliente.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(proveedor =>
                ConexionWebhookSegura.CrearManejador(proveedor.GetRequiredService<IOptions<WebhookConfirmacionFirmaOpciones>>().Value));
        services.AddScoped<IEnviadorWebhookConfirmacionFirma, EnviadorWebhookConfirmacionFirma>();
        // Al terminar Firmar, llama una sola vez al webhook del registro Guardado (si lo tiene).
        services.AddScoped<IObservadorSolicitudFirmada, ObservadorWebhookConfirmacionFirma>();

        // Clientes de integración externa
        services.AddScoped<IEclisoftClient, EclisoftClient>();                                   // firma síncrona y onboarding
        services.AddScoped<IClienteMicroservicioClient, ClienteMicroservicioClient>();           // microservicio de clientes
        services.AddScoped<IColaPreFirmaClient, ColaPreFirmaClient>();                           // Azure Service Bus
        services.AddScoped<IGestorDocumentalDescargaClient, GestorDocumentalDescargaClient>();   // gestor documental (descarga)
        services.AddScoped<IGestorDocumentalSubidaClient, GestorDocumentalSubidaClient>();       // gestor documental (subida)
        services.AddScoped<IConsultaCrmClient, ConsultaCrmClient>();                             // consulta CRM

        // Correo SMTP (MailKit): sección "Smtp" y, si no está completa, credencial ENVIOCORREOELECTRONICO del catálogo.
        services.AddOptions<CorreoOpciones>().Bind(configuracion.GetSection(CorreoOpciones.Seccion));
        services.AddScoped<IServicioCorreo, ServicioCorreoSmtp>();

        // El manejador de notificaciones se expone también por su contrato.
        services.AddScoped<IEnvioNotificacionSolicitud>(sp => sp.GetRequiredService<EnviarNotificacionSolicitudManejador>());

        return services;
    }

    /// <summary>Mapea los endpoints del módulo Firmas bajo <c>/api/equisigner</c>.</summary>
    public static IEndpointRouteBuilder MapFirmas(this RouteGroupBuilder api)
    {
        var grupoAplicacion = api.MapGroup("/equisigner/aplicacion").WithTags("Equisigner - Aplicacion");
        grupoAplicacion.MapObtenerTodosAplicacionesPuntoEntrada();

        var grupoCertificado = api.MapGroup("/equisigner/certificado").WithTags("Equisigner - Certificado");
        grupoCertificado.MapCrearCertificadoPuntoEntrada();
        grupoCertificado.MapEditarCertificadoPuntoEntrada();
        grupoCertificado.MapEliminarCertificadoPuntoEntrada();
        grupoCertificado.MapObtenerCertificadoPorIdPuntoEntrada();
        grupoCertificado.MapObtenerCertificadoPorAcronimoPuntoEntrada();
        grupoCertificado.MapObtenerTodosCertificadosPuntoEntrada();

        var grupoCatalogoCredencial = api.MapGroup("/equisigner/catalogo-credencial").WithTags("Equisigner - Catalogo de credenciales");
        grupoCatalogoCredencial.MapCrearCatalogoCredencialPuntoEntrada();
        grupoCatalogoCredencial.MapEditarCatalogoCredencialPuntoEntrada();
        grupoCatalogoCredencial.MapEliminarCatalogoCredencialPuntoEntrada();
        grupoCatalogoCredencial.MapObtenerCatalogoCredencialPorIdPuntoEntrada();
        grupoCatalogoCredencial.MapObtenerTodosCatalogoCredencialesPuntoEntrada();

        var grupoCliente = api.MapGroup("/equisigner/cliente").WithTags("Equisigner - Cliente");
        grupoCliente.MapEditarClientePuntoEntrada();
        grupoCliente.MapObtenerClientePorIdentificacionPuntoEntrada();
        grupoCliente.MapObtenerTodosClientesPuntoEntrada();
        grupoCliente.MapSincronizarClienteDesdeMicroservicioPuntoEntrada();

        var grupoEntidad = api.MapGroup("/equisigner/entidad").WithTags("Equisigner - Entidad");
        grupoEntidad.MapObtenerTodosEntidadesPuntoEntrada();

        var grupoEstado = api.MapGroup("/equisigner/estado").WithTags("Equisigner - Estado");
        grupoEstado.MapObtenerTodosEstadosPuntoEntrada();

        var grupoTipo = api.MapGroup("/equisigner/tipo").WithTags("Equisigner - Tipo");
        grupoTipo.MapObtenerTodosTiposPuntoEntrada();

        var grupoMenu = api.MapGroup("/equisigner/menu").WithTags("Equisigner - Menu");
        grupoMenu.MapObtenerTodosMenusPuntoEntrada();

        var grupoUsuarioPortal = api.MapGroup("/equisigner/usuario-portal").WithTags("Equisigner - Usuario portal");
        grupoUsuarioPortal.MapObtenerMenusPorUsuarioPortalPuntoEntrada();
        grupoUsuarioPortal.MapObtenerTodosUsuariosPortalPuntoEntrada();
        grupoUsuarioPortal.MapVerificarUsuarioPortalPuntoEntrada();
        grupoUsuarioPortal.MapModificarUsuarioPortalPuntoEntrada();
        grupoUsuarioPortal.MapCambiarEstadoUsuarioPortalPuntoEntrada();
        grupoUsuarioPortal.MapAsignarMenuUsuarioPortalPuntoEntrada();
        grupoUsuarioPortal.MapDesasignarMenuUsuarioPortalPuntoEntrada();

        var grupoDiagnostico = api.MapGroup("/equisigner/diagnostico").WithTags("Equisigner - Diagnostico (solo Development)");
        grupoDiagnostico.MapDiagnosticoEclisoftPuntoEntrada();
        grupoDiagnostico.MapDiagnosticoCorreoPuntoEntrada();

        var grupoEclisoft = api.MapGroup("/equisigner/eclisoft").WithTags("Equisigner - Eclisoft");
        grupoEclisoft.MapAutenticarEclisoftPuntoEntrada();
        grupoEclisoft.MapCrearSolicitudEclisoftPuntoEntrada();
        grupoEclisoft.MapSubirDocumentoEclisoftPuntoEntrada();
        grupoEclisoft.MapSubirImagenEclisoftPuntoEntrada();
        grupoEclisoft.MapGenerarOtpEclisoftPuntoEntrada();
        grupoEclisoft.MapFirmarEclisoftPuntoEntrada();
        grupoEclisoft.MapConsultarDocumentoFirmadoEclisoftPuntoEntrada();

        var grupoSolicitud = api.MapGroup("/equisigner/solicitud").WithTags("Equisigner - Solicitud");
        grupoSolicitud.MapCrearSolicitudPuntoEntrada();
        grupoSolicitud.MapCrearSolicitudAcreditadaPuntoEntrada();
        grupoSolicitud.MapCrearSolicitudMaestraPuntoEntrada();
        grupoSolicitud.MapCrearSolicitudMasivaPuntoEntrada();
        grupoSolicitud.MapCrearSolicitudesMasivasPuntoEntrada();
        grupoSolicitud.MapBuscarSolicitudesPuntoEntrada();
        grupoSolicitud.MapObtenerSolicitudPorGuidPuntoEntrada();
        grupoSolicitud.MapBuscarSolicitudUnicaSinDocumentoPuntoEntrada();
        grupoSolicitud.MapBuscarSolicitudUnicaPuntoEntrada();
        grupoSolicitud.MapBuscarUltimoEstadoSolicitudPuntoEntrada();
        grupoSolicitud.MapBuscarUltimoEstadoGuidSolicitudPuntoEntrada();
        grupoSolicitud.MapAnularSolicitudPuntoEntrada();
        grupoSolicitud.MapAnularSolicitudGuidPuntoEntrada();
        grupoSolicitud.MapRechazarSolicitudPuntoEntrada();
        grupoSolicitud.MapFallarSolicitudPuntoEntrada();
        grupoSolicitud.MapFirmarSolicitudPuntoEntrada();
        grupoSolicitud.MapReenviarSolicitudPuntoEntrada();
        grupoSolicitud.MapPreFirmarPuntoEntrada();
        grupoSolicitud.MapPreFirmarMasivosPuntoEntrada();
        grupoSolicitud.MapEjecutarReprocesosPuntoEntrada();

        var grupoSolicitudDetalle = api.MapGroup("/equisigner/solicitud-detalle").WithTags("Equisigner - Solicitud detalle");
        grupoSolicitudDetalle.MapObtenerSolicitudDetallePorGuidPuntoEntrada();
        grupoSolicitudDetalle.MapBuscarSolicitudDetallePuntoEntrada();
        grupoSolicitudDetalle.MapReenviarSolicitudDetallePuntoEntrada();
        grupoSolicitudDetalle.MapFirmarSolicitudDetallePuntoEntrada();
        grupoSolicitudDetalle.MapEnviarSolicitudDetallePuntoEntrada();

        var grupoFirmaPublica = api.MapGroup("/equisigner/firma-publica").WithTags("Equisigner - Firma publica");
        grupoFirmaPublica.MapFirmaPublicaPuntoEntrada();

        var grupoDocumento = api.MapGroup("/equisigner/documento").WithTags("Equisigner - Documento");
        grupoDocumento.MapObtenerDocumentosPorSolicitudPuntoEntrada();
        grupoDocumento.MapDescargarDocumentoPuntoEntrada();

        return api;
    }
}
