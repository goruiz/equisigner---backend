using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarNotificacionCrmEventos;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using EntidadFirmaEntidad = Equisigner.Features.Firmas.Entidad.EntidadFirmaEntidad;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>
/// Equivalente al contrato publico legacy <c>SolicitudController.Firmar</c> /
/// <c>Modelos/Solicitud.cs::Firmar</c>: busca la solicitud vigente para el Guid/Identificacion/
/// Entidad recibidos, y si ya esta firmada retorna la solicitud existente (idempotencia); en
/// caso contrario invoca el pipeline sincrono ECLISOFT (equivalente a
/// <c>Firma.FirmarSinOTP</c>), persiste la nueva <see cref="SolicitudEntidad"/> y sus
/// <see cref="DocumentoEntidad"/>, intenta la subida best-effort al Gestor Documental y despacha
/// las notificaciones/redirecciones CRM, replicando el envelope <c>IRespuesta&lt;Entidades.Solicitud&gt;</c>
/// observado por el front Angular (<c>firma-modelo.service.ts::firmarSolicitud</c>).
/// </summary>
public class FirmarSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<FirmarSolicitudSolicitudDto> validador,
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    SubirDocumentoGestorDocumentalManejador subirDocumentoGestorDocumentalManejador,
    EnviarRedireccionCrmManejador enviarRedireccionCrmManejador,
    EnviarNotificacionCrmEventosManejador enviarNotificacionCrmEventosManejador,
    EnviarNotificacionSolicitudManejador enviarNotificacionSolicitudManejador,
    ILogger<FirmarSolicitudManejador> logger,
    Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos,
    IEnumerable<IObservadorSolicitudFirmada> observadores)
{
    private const string IdentificadorAutenticacion = "ECLISOFTAUTENTICACION";
    private const string IdentificadorAutenticacionOtp = "ECLISOFTAUTENTICACIONOTP";
    private const string IdentificadorCrearSolicitud = "ECLISOFTCREARSOLICITUD";
    private const string IdentificadorSubirDocumento = "ECLISOFTSUBIRDOCUMENTO";
    private const string IdentificadorSubirImagen = "ECLISOFTSUBIRIMAGEN";
    private const string IdentificadorGenerarOtp = "ECLISOFTGENERAROTP";
    private const string IdentificadorFirmarDocumento = "ECLISOFTFIRMARDOCUMENTO";
    private const string IdentificadorConsultarDocumentoFirmado = "ECLISOFTCONSULTARDOCUMENTOFIRMADO";

    public async Task<FirmarSolicitudRespuestaDto> EjecutarAsync(FirmarSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultadoValidacion = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultadoValidacion.IsValid)
            throw new ValidacionAppException(resultadoValidacion.Errors);

        await using var control = await ControlIntentoFirma.AdquirirAsync(fabricaContexto, "Solicitud", solicitud.Guid, cancellationToken);
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await dbContext.EntidadesFirma
            .FirstOrDefaultAsync(e => e.Id == solicitud.Entidad, cancellationToken)
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        var solicitudFirmada = await dbContext.Solicitudes
            .Where(s => s.IdDependiente == solicitud.Guid
                && s.Identificacion == solicitud.Identificacion
                && s.EntidadId == entidad.Id
                && s.Estado != null && s.Estado.IdLegacy == ConstantesLegacy.Estados.Firmado)
            .OrderByDescending(s => s.FechaIngreso)
            .ThenByDescending(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var intentoExistente = await ControlIntentoFirma.VerificarAsync(dbContext, "Solicitud", solicitud.Guid, solicitudFirmada?.Id, cancellationToken);

        if (solicitudFirmada is not null)
        {
            if (string.IsNullOrWhiteSpace(solicitudFirmada.SignUuid))
                throw new ReglaNegocioException("La solicitud firmada no tiene SignUuid; requiere revision manual.");

            var documentosFirmados = await dbContext.Documentos
                .Where(d => d.SolicitudId == solicitudFirmada.Id)
                .ToListAsync(cancellationToken);
            ControlIntentoFirma.VerificarResultado(intentoExistente, solicitudFirmada.SignUuid, solicitudFirmada.DocId, documentosFirmados.Count);
            await DocumentosFirmaUtilitario.LeerDocumentosAsync(documentosFirmados, almacenDocumentos, cancellationToken);
            await NotificarObservadoresAsync(new(solicitud.Guid, solicitudFirmada.Id, entidad.Id, EsReintento: true));

            return new FirmarSolicitudRespuestaDto
            {
                Codigo = 200,
                Mensaje = "Exito",
                Datos = MapearDatos(solicitudFirmada)
            };
        }

        var estadoFirmadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Firmado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (estadoFirmadoId == Guid.Empty)
            throw new ReglaNegocioException("No se encontro el estado Firmado.");

        var solicitudEntidad = await dbContext.Solicitudes
            .Where(s => s.IdDependiente == solicitud.Guid
                && s.Identificacion == solicitud.Identificacion
                && s.EntidadId == entidad.Id
                && FechaEcuador.Ahora <= s.FechaVigencia)
            .OrderByDescending(s => s.FechaVigencia)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException("Solicitud", solicitud.Guid);

        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion, cancellationToken);

        // ETAPA 0: Pipeline sincrono ECLISOFT (equivalente a modeloFirma.FirmarSinOTP(datos)).
        var (archivosFirmados, signUuidFirma, docIdFirma, intento) = await FirmarEnEclisoftAsync(dbContext, solicitudEntidad, entidad, solicitud, cancellationToken);

        // Equivalente a ActualizarSolicitudValida(datos.Guid) del legacy, tras la firma exitosa.
        var solicitudRaiz = await dbContext.Solicitudes
            .FirstOrDefaultAsync(s => s.Id == solicitud.Guid, cancellationToken);
        if (solicitudRaiz is not null)
            solicitudRaiz.SolicitudValida = 1;

        var nuevaSolicitud = new SolicitudEntidad
        {
            Id = Guid.NewGuid(),
            EstadoId = estadoFirmadoId,
            EntidadId = entidad.Id,
            SubEntidadId = solicitud.SubEntidadId.HasValue && solicitud.SubEntidadId.Value > 0
                ? solicitudEntidad.SubEntidadId
                : solicitudEntidad.SubEntidadId,
            Codigo = solicitud.Codigo,
            IdDependiente = solicitud.Guid,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            EmailNotificantes = solicitud.EmailNotificantes,
            Celular = solicitud.Celular ?? string.Empty,
            FechaIngreso = FechaEcuador.Ahora,
            FechaVigencia = FechaEcuador.Ahora.AddMonths(entidad.MesesVigencia),
            IngresoGestorDocumental = solicitud.IngresoGestorDocumental,
            SignUuid = signUuidFirma,
            DocId = docIdFirma,
            UrlFirma = string.Empty,
            MotivoRechazo = string.Empty,
            SolicitudValida = 0,
            // Equivalente al legacy `solicitud.Usuario = datos.OTP;` en Modelos/Solicitud.cs::Firmar.
            Usuario = solicitud.OTP
        };

        // ETAPA 1: Persistencia Base Local Inmediata (Solicitud y Documentos en BD).
        dbContext.Solicitudes.Add(nuevaSolicitud);

        var nombreCliente = cliente is not null
            ? $"{cliente.Nombres} {cliente.ApellidoPaterno} {cliente.ApellidoMaterno}".Trim()
            : string.Empty;

        var documentosNuevos = new List<DocumentoEntidad>();
        for (var i = 0; i < archivosFirmados.Count; i++)
        {
            var nombreArchivo = ObtenerNombreArchivo(entidad, solicitud, i, archivosFirmados.Count);

            var documentoNuevo = new DocumentoEntidad
            {
                Id = Guid.NewGuid(),
                SolicitudId = nuevaSolicitud.Id,
                Nombre = nombreArchivo,
                Extension = ".pdf",
                Tipo = "application/pdf",
                FechaCreacion = FechaEcuador.Ahora
            };
            await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.GuardarContenidoAsync(documentoNuevo, almacenDocumentos, nuevaSolicitud.Id, archivosFirmados[i], cancellationToken);
            documentosNuevos.Add(documentoNuevo);
        }

        dbContext.Documentos.AddRange(documentosNuevos);
        intento.ResultadoId = nuevaSolicitud.Id;
        intento.FechaFinalizacion = FechaEcuador.Ahora;
        await using (var transaccion = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }

        // ETAPA 2: Integracion con Gestor Documental (Aislado y Tolerante a Fallos).
        if (entidad.SubirGestorDocumental == 1)
        {
            for (var i = 0; i < documentosNuevos.Count; i++)
            {
                try
                {
                    var documentoGestor = new SubirDocumentoGestorDocumentalDto
                    {
                        Identificacion = solicitud.Identificacion,
                        Nombre = nombreCliente,
                        Tipo = SubirDocumentoGestorDocumentalManejador.ObtenerTipoDocumento(solicitud.Identificacion),
                        Clase = entidad.Clase,
                        SubClase = entidad.SubClase,
                        TipoDocumento = entidad.TipoDocumento,
                        NombreArchivo = documentosNuevos[i].Nombre,
                        ExtensionArchivo = "pdf",
                        ArchivoBase64 = Convert.ToBase64String(archivosFirmados[i]),
                        Codigo = solicitud.Codigo,
                        FechaFirma = DateTime.Now.ToString("yyyy-MM-dd")
                    };

                    (bool exitoso, string? mensaje) resultadoGestorDocumental = await subirDocumentoGestorDocumentalManejador.EjecutarAsync(
                        entidad, documentoGestor, entidad.IdLegacy ?? 0, cancellationToken);

                    if (!resultadoGestorDocumental.exitoso)
                    {
                        logger.LogWarning("Fallo la subida al Gestor Documental para la Solicitud {Guid}: {Mensaje}", nuevaSolicitud.Id, resultadoGestorDocumental.mensaje);
                        continue;
                    }

                    // Equivalente al legacy `ActualizarEstadoIngresoGestorDocumenal(guid, ...)`
                    // (Modelos/Solicitud.cs::Firmar): marca el ingreso exitoso al Gestor Documental.
                    nuevaSolicitud.IngresoGestorDocumental = 1;
                    nuevaSolicitud.DescripcionIngresoGestorDocumental = resultadoGestorDocumental.mensaje;
                }
                catch (Exception exGestorDocumental)
                {
                    logger.LogError(exGestorDocumental, "Error subiendo al Gestor Documental para la Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exGestorDocumental.Message);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // ETAPA 3: Redireccion / Webhook + sincronizacion CRM (Aislado y Tolerante a Fallos).
        try
        {
            await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, ConstantesLegacy.Estados.Firmado, cancellationToken);
        }
        catch (Exception exRedireccion)
        {
            logger.LogError(exRedireccion, "Error en redireccion/webhook para Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exRedireccion.Message);
        }

        // ETAPA 3.1: Notificacion por correo de "firmado exitosamente" (equivalente a
        // Notificaciones.EnviarCorreoElectronico(tipo: 2) del legacy, aislada y tolerante a fallos).
        try
        {
            await enviarNotificacionSolicitudManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
            {
                SolicitudId = nuevaSolicitud.Id,
                EntidadId = entidad.Id,
                Identificacion = nuevaSolicitud.Identificacion,
                Email = nuevaSolicitud.Email,
                EmailNotificantes = nuevaSolicitud.EmailNotificantes,
                Codigo = nuevaSolicitud.Codigo,
                UrlFirma = nuevaSolicitud.UrlFirma,
                IdentificadorPlantilla = "PLANTILLACORREOELECTRONICOFIRMADO",
                Archivos = archivosFirmados
            }, cancellationToken);
        }
        catch (Exception exNotificacion)
        {
            logger.LogError(exNotificacion, "Error enviando notificacion de firma exitosa para Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exNotificacion.Message);
        }

        // ETAPA 4: Servicios satelite especificos por entidad (Aislados y Tolerantes a Fallos).
        try
        {
            if (entidad.IdLegacy == ConstantesLegacy.Entidad.Fianzas)
                await enviarNotificacionCrmEventosManejador.NotificarGarantesAsync(solicitud.Identificacion, cancellationToken);
            else if (entidad.IdLegacy == ConstantesLegacy.Entidad.Finiquito)
                await enviarNotificacionCrmEventosManejador.EjecutarFiniquitoAsync(solicitud.Codigo ?? string.Empty, cancellationToken);
        }
        catch (Exception exCrmEventos)
        {
            logger.LogError(exCrmEventos, "Error ejecutando servicios satelite CRM para Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exCrmEventos.Message);
        }

        // ETAPA 5: Observadores de solicitud firmada (aislados y tolerantes a fallos).
        await NotificarObservadoresAsync(new(solicitud.Guid, nuevaSolicitud.Id, entidad.Id, EsReintento: false));

        return new FirmarSolicitudRespuestaDto
        {
            Codigo = 200,
            Mensaje = "Exito",
            Datos = MapearDatos(nuevaSolicitud)
        };
    }

    /// <summary>
    /// Orquesta el pipeline sincrono contra ECLISOFT (autenticar, crear solicitud, subir
    /// documento(s), subir imagen QR, generar OTP, firmar y consultar documento(s) firmado(s)),
    /// equivalente al legacy <c>Firma.FirmarSinOTP</c> (Modelos/Firma.cs). Cualquier fallo en un
    /// paso intermedio detiene el flujo y lanza <see cref="ReglaNegocioException"/>.
    /// </summary>
    private async Task<(List<byte[]> Archivos, string SignUuid, string DocId, IntentoFirmaEntidad Intento)> FirmarEnEclisoftAsync(
        Equisigner.Infrastructure.Persistence.BddEquisignerContext dbContext,
        SolicitudEntidad solicitudEntidad,
        EntidadFirmaEntidad entidad,
        FirmarSolicitudSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var documentos = await dbContext.Documentos
            .Where(d => d.SolicitudId == solicitudEntidad.Id)
            .ToListAsync(cancellationToken);
        var contenidos = await DocumentosFirmaUtilitario.LeerDocumentosAsync(documentos, almacenDocumentos, cancellationToken);

        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion, cancellationToken);

        var credencialAutenticacion = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(
            solicitud.VerificacionOTP == 1 ? IdentificadorAutenticacionOtp : IdentificadorAutenticacion,
            cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{(solicitud.VerificacionOTP == 1 ? IdentificadorAutenticacionOtp : IdentificadorAutenticacion)}' en el catalogo.");

        var autenticacion = await eclisoftClient.AutenticarAsync(
            credencialAutenticacion.Url ?? string.Empty,
            credencialAutenticacion.Usuario ?? string.Empty,
            credencialAutenticacion.Contrasena ?? string.Empty,
            cancellationToken);

        if (!autenticacion.Exitoso || string.IsNullOrEmpty(autenticacion.Datos?.IdToken))
            throw new ReglaNegocioException($"Fallo la autenticacion en ECLISOFT: {autenticacion.Mensaje}");

        autenticacion.Datos.Otp = credencialAutenticacion.Otp;
        var token = autenticacion.Datos.IdToken;

        var credencialCrearSolicitud = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCrearSolicitud, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorCrearSolicitud}' en el catalogo.");

        var clienteEclisoft = new EclisoftClienteDto
        {
            Nombres = cliente?.Nombres,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            Celular = solicitud.Celular,
            Provincia = cliente?.Provincia,
            Ciudad = cliente?.Ciudad,
            Direccion = cliente?.Direccion,
            ApellidoPaterno = cliente?.ApellidoPaterno,
            ApellidoMaterno = cliente?.ApellidoMaterno
        };

        var intento = await ControlIntentoFirma.IniciarAsync(dbContext, "Solicitud", solicitud.Guid, entidad.Id, solicitud.Identificacion, cancellationToken);
        var crearSolicitud = await eclisoftClient.CrearSolicitudAsync(credencialCrearSolicitud.Url ?? string.Empty, token, clienteEclisoft, cancellationToken);
        if (!crearSolicitud.Exitoso || !crearSolicitud.Datos.HasValue || crearSolicitud.Datos.Value <= 0)
            throw new ReglaNegocioException($"No se obtuvo un identificador valido de ECLISOFT; requiere conciliacion manual. {crearSolicitud.Mensaje}");

        var signUuid = crearSolicitud.Datos.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        intento.SignUuid = signUuid;
        await dbContext.SaveChangesAsync(cancellationToken);

        var credencialSubirDocumento = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorSubirDocumento, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorSubirDocumento}' en el catalogo.");

        // Equivalente al legacy Firma.FirmarSinOTP: el id usado luego para firmar (FDocumentos.id)
        // es el id devuelto por ECLISOFT en la subida (doc.detail[0].id), no el id local de la BD.
        var idsDocumentosEclisoft = new Dictionary<Guid, string>();

        foreach (var documento in documentos)
        {
            var subidaDocumento = await eclisoftClient.SubirDocumentoAsync(
                credencialSubirDocumento.Url ?? string.Empty,
                signUuid,
                token,
                $"{documento.Nombre}.{documento.Extension}",
                contenidos[documento.Id],
                cancellationToken);

            if (!subidaDocumento.Exitoso)
                throw new ReglaNegocioException($"Fallo la subida del documento '{documento.Nombre}' en ECLISOFT: {subidaDocumento.Mensaje}");

            if (string.IsNullOrWhiteSpace(subidaDocumento.Datos))
                throw new ReglaNegocioException($"ECLISOFT no retorno un id valido para el documento '{documento.Nombre}' subido.");

            idsDocumentosEclisoft[documento.Id] = subidaDocumento.Datos;
        }

        if (idsDocumentosEclisoft.Values.Distinct(StringComparer.Ordinal).Count() != documentos.Count)
            throw new ReglaNegocioException("ECLISOFT devolvio identificadores de documentos repetidos; requiere conciliacion manual.");

        var credencialSubirImagen = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorSubirImagen, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorSubirImagen}' en el catalogo.");

        // Equivalente al legacy `Firma.SubirImagen`: el QR codifica un texto compuesto con los
        // datos del firmante, no solo el signUuid.
        var nombreFirmante = !string.IsNullOrWhiteSpace(solicitud.Nombre)
            ? solicitud.Nombre
            : cliente?.Nombres ?? string.Empty;

        var textoQr = $"Identificación: {solicitud.Identificacion}\n" +
            $"Nombre: {nombreFirmante}\n" +
            $"Correo Electrónico: {solicitud.Email}\n" +
            $"Fecha Firma: {DateTime.Now:yyyy-MM-dd}";

        var qrBytes = GenerarQrUtilitario.Generar(textoQr);
        var subidaImagen = await eclisoftClient.SubirImagenAsync(credencialSubirImagen.Url ?? string.Empty, signUuid, token, qrBytes, "qr.png", cancellationToken);
        if (!subidaImagen.Exitoso)
            throw new ReglaNegocioException($"Fallo la subida de la imagen QR en ECLISOFT: {subidaImagen.Mensaje}");

        var credencialGenerarOtp = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorGenerarOtp, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorGenerarOtp}' en el catalogo.");

        var generarOtp = await eclisoftClient.GenerarOtpAsync(credencialGenerarOtp.Url ?? string.Empty, signUuid, token, cancellationToken);
        if (!generarOtp.Exitoso)
            throw new ReglaNegocioException($"Fallo la generacion del OTP en ECLISOFT: {generarOtp.Mensaje}");

        var otp = autenticacion.Datos.Otp;

        var credencialFirmarDocumento = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorFirmarDocumento, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorFirmarDocumento}' en el catalogo.");

        // Equivalente al legacy `datos.PosicionFirma = entidad.PosicionFirma;` en Solicitud.Firmar:
        // la posicion de firma siempre se toma de la configuracion de la Entidad, no del request.
        var posicionFirma = entidad.PosicionFirma;

        // Equivalente al legacy `firmaDocumentos.page = solicitud.Pagina;` en Firma.FirmarSinOTP:
        // la pagina si proviene del request, con el valor persistido como respaldo.
        var pagina = !string.IsNullOrWhiteSpace(solicitud.Pagina)
            ? solicitud.Pagina
            : solicitudEntidad.Pagina?.ToString() ?? "0";

        var posiciones = documentos
            .Where(documento => idsDocumentosEclisoft.ContainsKey(documento.Id))
            .Select(documento => new EclisoftDocumentoFirmaDto
            {
                Id = idsDocumentosEclisoft[documento.Id],
                Posicion = posicionFirma ?? "10, 10, 150, 59",
                Pagina = pagina
            })
            .ToList();

        var firmarDocumento = await eclisoftClient.FirmarDocumentoAsync(credencialFirmarDocumento.Url ?? string.Empty, signUuid, token, otp, posiciones, cancellationToken);
        if (!firmarDocumento.Exitoso)
            throw new ReglaNegocioException($"Fallo la firma del documento en ECLISOFT: {firmarDocumento.Mensaje}");

        var credencialConsultarDocumentoFirmado = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorConsultarDocumentoFirmado, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorConsultarDocumentoFirmado}' en el catalogo.");

        var idsDocumentos = documentos
            .Where(documento => idsDocumentosEclisoft.ContainsKey(documento.Id))
            .Select(documento => idsDocumentosEclisoft[documento.Id])
            .ToList();
        var documentosFirmadosBase64 = await eclisoftClient.ConsultarDocumentoFirmadoAsync(credencialConsultarDocumentoFirmado.Url ?? string.Empty, signUuid, token, idsDocumentos, cancellationToken);

        var archivosFirmados = documentosFirmadosBase64
            .Select(Convert.FromBase64String)
            .ToList();
        if (archivosFirmados.Count != documentos.Count || archivosFirmados.Any(archivo => archivo.Length == 0))
            throw new ReglaNegocioException("ECLISOFT no devolvio todos los documentos firmados con contenido; requiere conciliacion manual.");

        // Equivalente al legacy `solicitud.SignUuid = rsFirma.Datos.SignUuid; solicitud.DocId = rsFirma.Datos.DocId;`
        // en Modelos/Solicitud.cs::Firmar: SignUuid es el signuuid de ECLISOFT de ESTA firma (no el de
        // la solicitud anterior) y DocId es la lista serializada de ids de documentos de ECLISOFT.
        var docId = System.Text.Json.JsonSerializer.Serialize(idsDocumentos);

        return (archivosFirmados, signUuid, docId, intento);
    }

    /// <summary>
    /// Notifica a cada <see cref="IObservadorSolicitudFirmada"/> por separado; nunca lanza. Usa
    /// CancellationToken.None porque la firma ya esta confirmada y no debe cortarse si el cliente se desconecta.
    /// </summary>
    private async Task NotificarObservadoresAsync(SolicitudFirmadaEvento evento)
    {
        foreach (var observador in observadores)
        {
            try
            {
                await observador.SolicitudFirmadaAsync(evento, CancellationToken.None);
            }
            catch (Exception exObservador)
            {
                logger.LogError(exObservador,
                    "Error en el observador {Observador} para la Solicitud original {SolicitudOriginalId} (firmada {SolicitudFirmadaId}): {Message}",
                    observador.GetType().Name, evento.SolicitudOriginalId, evento.SolicitudFirmadaId, exObservador.Message);
            }
        }
    }

    private static FirmarSolicitudDatosDto MapearDatos(SolicitudEntidad solicitud) => new()
    {
        Id = solicitud.Id,
        EstadoId = solicitud.EstadoId,
        EntidadId = solicitud.EntidadId,
        SubEntidadId = solicitud.SubEntidadId,
        Codigo = solicitud.Codigo,
        IdDependiente = solicitud.IdDependiente,
        Identificacion = solicitud.Identificacion,
        Email = solicitud.Email,
        Celular = solicitud.Celular,
        FechaIngreso = solicitud.FechaIngreso,
        FechaVigencia = solicitud.FechaVigencia,
        IngresoGestorDocumental = solicitud.IngresoGestorDocumental,
        DescripcionIngresoGestorDocumental = solicitud.DescripcionIngresoGestorDocumental,
        SignUuid = solicitud.SignUuid,
        DocId = solicitud.DocId,
        UrlFirma = solicitud.UrlFirma,
        MotivoRechazo = solicitud.MotivoRechazo,
        SolicitudValida = solicitud.SolicitudValida
    };

    /// <summary>
    /// Equivalente al bloque de adecuacion del nombre de archivo en el legacy
    /// <c>Modelos/Solicitud.cs::Firmar</c> (dentro del foreach de <c>rsFirma.Datos.Archivo</c>):
    /// el nombre del documento firmado varia segun el tipo de Entidad.
    /// Con mas de un documento se agrega el sufijo <c>-{numero}</c> (numero desde 1) para que
    /// cada documento tenga un nombre unico en el Gestor Documental (LEMFiles), que reemplaza el archivo con el
    /// mismo nombre. Con un solo documento el nombre no cambia. Documentos Regulatorios conserva su
    /// <c>{contador}</c> original (ya era unico por documento) y no lleva sufijo.
    /// </summary>
    private static string ObtenerNombreArchivo(EntidadFirmaEntidad entidad, FirmarSolicitudSolicitudDto solicitud, int contador, int totalDocumentos)
    {
        var sufijo = totalDocumentos > 1 ? $"-{contador + 1}" : string.Empty;

        if (entidad.IdLegacy == ConstantesLegacy.Entidad.RolPago || entidad.IdLegacy == ConstantesLegacy.Entidad.FormularioEmpleados)
            return $"{solicitud.Codigo}{sufijo}";

        if (entidad.IdLegacy == ConstantesLegacy.Entidad.DocumentosRegulatorios)
        {
            var fecha = DateTime.Now.ToString("yyyyMMddhhmmss");
            return $"{solicitud.Identificacion} - {entidad.Descripcion?.ToUpper()} {DateTime.Now.Year} - {fecha}{contador}";
        }

        if (entidad.IdLegacy == ConstantesLegacy.Entidad.Fianzas)
        {
            var fecha = DateTime.Now.ToString("dd/MM/yyyy");
            return $"{solicitud.Identificacion} INFORMACION BASICA CLIENTE {fecha}{sufijo}";
        }

        if (entidad.IdLegacy == ConstantesLegacy.Entidad.Finiquito)
        {
            var fecha = FormatearFecha(DateTime.Now);
            return $"{solicitud.Identificacion} - {solicitud.Codigo} - {entidad.Descripcion?.ToUpper()} - {fecha}{sufijo}";
        }

        var fechaDefecto = FormatearFecha(DateTime.Now);
        return $"{solicitud.Identificacion} - {entidad.Descripcion?.ToUpper()} - {fechaDefecto}{sufijo}";
    }

    /// <summary>
    /// Equivalente al legacy <c>Utilitarios.Utilitarios.FormatDate(DateTime)</c>: retorna
    /// "{MES EN ESPANOL} {ANIO}" (ej. "ENERO 2025").
    /// </summary>
    private static string FormatearFecha(DateTime fecha)
    {
        var meses = new[]
        {
            "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO",
            "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE"
        };

        return $"{meses[fecha.Month - 1]} {fecha.Year}";
    }
}
