using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarNotificacionCrmEventos;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using EntidadFirmaEntidad = Equisigner.Features.Firmas.Entidad.EntidadFirmaEntidad;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>
/// Busca la solicitud vigente para el Guid/Identificacion/Entidad recibidos y, si ya esta firmada, retorna la solicitud
/// existente (idempotencia); en caso contrario invoca el pipeline sincrono ECLISOFT, persiste la nueva
/// <see cref="SolicitudEntidad"/> y sus <see cref="DocumentoEntidad"/>, intenta la subida best-effort al Gestor Documental
/// y despacha las notificaciones/redirecciones CRM.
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
    IAlmacenDocumentos almacenDocumentos,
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
        try
        {
            return await EjecutarConTrazaAsync(solicitud, cancellationToken);
        }
        catch (Exception excepcion)
        {
            var motivo = excepcion is EclisoftNoDisponibleException noDisponible ? noDisponible.Detalle : excepcion.Message;
            TrazaFirma.Titulo("LA FIRMA FALLO (no se guardó nada como firmado)", $"{excepcion.GetType().Name}: {motivo}");
            logger.LogWarning(excepcion, "La firma de la solicitud {Guid} falló ({Tipo}): {Motivo}", solicitud.Guid, excepcion.GetType().Name, motivo);
            throw;
        }
    }

    private async Task<FirmarSolicitudRespuestaDto> EjecutarConTrazaAsync(FirmarSolicitudSolicitudDto solicitud, CancellationToken cancellationToken)
    {
        var resultadoValidacion = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultadoValidacion.IsValid)
            throw new ValidacionAppException(resultadoValidacion.Errors);

        await using var control = await ControlIntentoFirma.AdquirirAsync(fabricaContexto, "Solicitud", solicitud.Guid, cancellationToken);
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await dbContext.EntidadesFirma
            .FirstOrDefaultAsync(e => e.Id == solicitud.Entidad, cancellationToken)
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        TrazaFirma.Titulo($"INICIO DE FIRMA  (solicitud {solicitud.Guid})",
            $"Firmante : {solicitud.Identificacion} | {solicitud.Email}",
            $"Entidad  : {entidad.Descripcion} (código {entidad.Codigo}) | exige OTP: {(entidad.Otp == 1 ? "sí" : "no")} | posición de firma: {entidad.PosicionFirma ?? "10, 10, 150, 59 (por defecto)"}",
            $"OTP digitado por el cliente: {(string.IsNullOrEmpty(solicitud.OTP) ? "(ninguno)" : solicitud.OTP)}");

        var solicitudFirmada = await dbContext.Solicitudes
            .Where(s => s.IdDependiente == solicitud.Guid
                && s.Identificacion == solicitud.Identificacion
                && s.EntidadId == entidad.Id
                && s.Estado != null && s.Estado.Codigo == CodigosCatalogo.Estados.Firmado)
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

            TrazaFirma.Titulo("YA ESTABA FIRMADA: no se llama a Eclisoft",
                $"Se devuelve la firma guardada: solicitud {solicitudFirmada.Id} (signuuid {solicitudFirmada.SignUuid})");
            return MapearRespuesta(solicitudFirmada);
        }

        var estadoFirmadoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Firmado, cancellationToken);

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

        // ETAPA 0: Pipeline sincrono ECLISOFT (autenticar, crear solicitud, subir documentos, firmar y consultar).
        var (archivosFirmados, signUuidFirma, docIdFirma, intento) = await FirmarEnEclisoftAsync(dbContext, solicitudEntidad, entidad, solicitud, cancellationToken);
        TrazaFirma.Titulo("ECLISOFT TERMINO LAS 7 LLAMADAS", $"signuuid = {signUuidFirma} | PDF firmados recibidos: {archivosFirmados.Count}");

        // Marca la solicitud original como ya procesada tras la firma exitosa.
        var solicitudRaiz = await dbContext.Solicitudes
            .FirstOrDefaultAsync(s => s.Id == solicitud.Guid, cancellationToken);
        if (solicitudRaiz is not null)
            solicitudRaiz.SolicitudValida = 1;

        var nuevaSolicitud = new SolicitudEntidad
        {
            Id = Guid.NewGuid(),
            EstadoId = estadoFirmadoId,
            EntidadId = entidad.Id,
            SubEntidadId = solicitudEntidad.SubEntidadId,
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
            await documentoNuevo.GuardarContenidoAsync(almacenDocumentos, nuevaSolicitud.Id, archivosFirmados[i], cancellationToken);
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
        TrazaFirma.Nota($"GUARDADO EN BD: nueva solicitud FIRMADA {nuevaSolicitud.Id} (hija de {solicitud.Guid}) con {documentosNuevos.Count} PDF firmado(s). Desde aquí la firma es definitiva.");
        TrazaFirma.Nota("Siguen, sin afectar la firma si fallan: gestor documental, CRM/webhook, correo 'firmado', servicios de Fianzas/Finiquito y observadores.");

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
                        FechaFirma = FechaEcuador.Ahora.ToString("yyyy-MM-dd")
                    };

                    (bool exitoso, string? mensaje) resultadoGestorDocumental = await subirDocumentoGestorDocumentalManejador.EjecutarAsync(
                        entidad, documentoGestor, cancellationToken);

                    if (!resultadoGestorDocumental.exitoso)
                    {
                        logger.LogWarning("Fallo la subida al Gestor Documental para la Solicitud {Guid}: {Mensaje}", nuevaSolicitud.Id, resultadoGestorDocumental.mensaje);
                        continue;
                    }

                    // Marca el ingreso exitoso al Gestor Documental.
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
            await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, CodigosCatalogo.Estados.Firmado, cancellationToken);
        }
        catch (Exception exRedireccion)
        {
            logger.LogError(exRedireccion, "Error en redireccion/webhook para Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exRedireccion.Message);
        }

        // ETAPA 3.1: Notificacion por correo de "firmado exitosamente" (aislada y tolerante a fallos).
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
            if (entidad.Codigo == CodigosCatalogo.Entidades.Fianzas)
                await enviarNotificacionCrmEventosManejador.NotificarGarantesAsync(solicitud.Identificacion, cancellationToken);
            else if (entidad.Codigo == CodigosCatalogo.Entidades.Finiquito)
                await enviarNotificacionCrmEventosManejador.EjecutarFiniquitoAsync(solicitud.Codigo ?? string.Empty, cancellationToken);
        }
        catch (Exception exCrmEventos)
        {
            logger.LogError(exCrmEventos, "Error ejecutando servicios satelite CRM para Solicitud {Guid}: {Message}", nuevaSolicitud.Id, exCrmEventos.Message);
        }

        // ETAPA 5: Observadores de solicitud firmada (aislados y tolerantes a fallos).
        await NotificarObservadoresAsync(new(solicitud.Guid, nuevaSolicitud.Id, entidad.Id, EsReintento: false));

        TrazaFirma.Titulo("FIRMA COMPLETADA", $"Solicitud firmada: {nuevaSolicitud.Id} | signuuid {nuevaSolicitud.SignUuid}");
        return MapearRespuesta(nuevaSolicitud);
    }

    /// <summary>
    /// Orquesta el pipeline sincrono contra ECLISOFT (autenticar, crear solicitud, subir
    /// documento(s), subir imagen QR, generar OTP, firmar y consultar documento(s) firmado(s)). Cualquier fallo en un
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
        TrazaFirma.Nota($"Equisigner leyó {documentos.Count} PDF original(es) del almacén: {string.Join(", ", documentos.Select(d => $"'{d.Nombre}' ({TrazaFirma.Tamano(contenidos[d.Id].Length)})"))}");
        TrazaFirma.Nota("Las URLs de cada paso salen de la tabla CatalogoCredencial (identificadores ECLISOFT...). Ahora las 7 llamadas a Eclisoft:");

        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion, cancellationToken);

        // Validación previa: revisa de una vez TODAS las credenciales de esta firma (existencia, URL, usuario/contraseña, OTP) para
        // no descubrir un problema de configuración a mitad del proceso, con la solicitud ya creada en Eclisoft.
        var identificadorAutenticacion = solicitud.VerificacionOTP == 1 ? IdentificadorAutenticacionOtp : IdentificadorAutenticacion;
        var requeridas = ReglasEclisoft.ParaFirma(solicitud.VerificacionOTP == 1).ToList();
        var credenciales = new Dictionary<string, CatalogoCredencialEntidad?>();
        foreach (var requerida in requeridas)
            credenciales[requerida.Identificador] = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(requerida.Identificador, cancellationToken);

        var hallazgos = ReglasEclisoft.Validar(requeridas, credenciales);
        foreach (var advertencia in hallazgos.Where(h => !h.EsError))
        {
            TrazaFirma.Nota($"ATENCION [{advertencia.Identificador}] {advertencia.Mensaje}");
            logger.LogWarning("Credencial {Identificador}: {Mensaje}", advertencia.Identificador, advertencia.Mensaje);
        }

        var erroresConfiguracion = hallazgos.Where(h => h.EsError).ToList();
        if (erroresConfiguracion.Count > 0)
        {
            foreach (var error in erroresConfiguracion)
                TrazaFirma.Nota($"CONFIGURACION INCORRECTA [{error.Identificador}] {error.Mensaje}");
            throw new ReglaNegocioException("La configuración de ECLISOFT está incompleta o es incorrecta: "
                + string.Join(" | ", erroresConfiguracion.Select(e => $"[{e.Identificador}] {e.Mensaje}")));
        }

        var credencialAutenticacion = credenciales[identificadorAutenticacion]!;

        // El OTP que se envía al firmar: el de la credencial y, si está vacío, el que digitó el cliente (el real, que Eclisoft le envía en el paso 5).
        var otpFirma = ReglasEclisoft.ElegirOtp(credencialAutenticacion.Otp, solicitud.OTP)
            ?? throw new ReglaNegocioException($"No hay OTP para firmar: la columna Otp de la credencial '{identificadorAutenticacion}' está vacía y el cliente no digitó ningún código.");

        var autenticacion = await eclisoftClient.AutenticarAsync(
            credencialAutenticacion.Url ?? string.Empty,
            credencialAutenticacion.Usuario ?? string.Empty,
            credencialAutenticacion.Contrasena ?? string.Empty,
            cancellationToken);

        if (!autenticacion.Exitoso || string.IsNullOrEmpty(autenticacion.Datos?.IdToken))
            throw new ReglaNegocioException($"Fallo la autenticacion en ECLISOFT: {autenticacion.Mensaje}");

        autenticacion.Datos.Otp = otpFirma;
        TrazaFirma.Nota($"OTP que se usará para firmar = {otpFirma} ({(string.IsNullOrWhiteSpace(credencialAutenticacion.Otp) ? "el que digitó el cliente: la columna Otp de la credencial está vacía" : $"columna Otp de la credencial '{identificadorAutenticacion}'")})");
        var token = autenticacion.Datos.IdToken;

        var credencialCrearSolicitud = credenciales[IdentificadorCrearSolicitud]!;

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

        if (cliente is null || ReglasEclisoft.EsRelleno(cliente.Nombres) || ReglasEclisoft.EsRelleno(cliente.ApellidoPaterno))
        {
            const string aviso = "Los nombres/apellidos del firmante están vacíos o son de relleno ('...'): Eclisoft puede rechazar la creación de la solicitud. "
                + "Cargue la credencial MICROSERVICIOSCONSULTARCLIENTE o envíe 'cliente' al crear la solicitud.";
            TrazaFirma.Nota($"ATENCION {aviso}");
            logger.LogWarning("Solicitud {Guid}: {Aviso}", solicitud.Guid, aviso);
        }

        var intento = await ControlIntentoFirma.IniciarAsync(dbContext, "Solicitud", solicitud.Guid, entidad.Id, solicitud.Identificacion, cancellationToken);
        var crearSolicitud = await eclisoftClient.CrearSolicitudAsync(credencialCrearSolicitud.Url ?? string.Empty, token, clienteEclisoft, cancellationToken);
        if (!crearSolicitud.Exitoso || !crearSolicitud.Datos.HasValue || crearSolicitud.Datos.Value <= 0)
            throw new ReglaNegocioException($"No se obtuvo un identificador valido de ECLISOFT; requiere conciliacion manual. {crearSolicitud.Mensaje}");

        var signUuid = crearSolicitud.Datos.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        intento.SignUuid = signUuid;
        await dbContext.SaveChangesAsync(cancellationToken);

        var credencialSubirDocumento = credenciales[IdentificadorSubirDocumento]!;

        // El id usado luego para firmar (FDocumentos.id)
        // es el id devuelto por ECLISOFT en la subida (doc.detail[0].id), no el id local de la BD.
        var idsDocumentosEclisoft = new Dictionary<Guid, string>();

        foreach (var documento in documentos)
        {
            var subidaDocumento = await eclisoftClient.SubirDocumentoAsync(
                credencialSubirDocumento.Url ?? string.Empty,
                signUuid,
                token,
                ReglasEclisoft.NombreArchivo(documento.Nombre, documento.Extension),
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

        var credencialSubirImagen = credenciales[IdentificadorSubirImagen]!;
        // El QR codifica un texto compuesto con los
        // datos del firmante, no solo el signUuid.
        var nombreFirmante = !string.IsNullOrWhiteSpace(solicitud.Nombre)
            ? solicitud.Nombre
            : cliente?.Nombres ?? string.Empty;

        var textoQr = $"Identificación: {solicitud.Identificacion}\n" +
            $"Nombre: {nombreFirmante}\n" +
            $"Correo Electrónico: {solicitud.Email}\n" +
            $"Fecha Firma: {FechaEcuador.Ahora:yyyy-MM-dd}";

        var qrBytes = GenerarQrUtilitario.Generar(textoQr);
        var subidaImagen = await eclisoftClient.SubirImagenAsync(credencialSubirImagen.Url ?? string.Empty, signUuid, token, qrBytes, "qr.png", cancellationToken);
        if (!subidaImagen.Exitoso)
            throw new ReglaNegocioException($"Fallo la subida de la imagen QR en ECLISOFT: {subidaImagen.Mensaje}");

        var credencialGenerarOtp = credenciales[IdentificadorGenerarOtp]!;

        var generarOtp = await eclisoftClient.GenerarOtpAsync(credencialGenerarOtp.Url ?? string.Empty, signUuid, token, cancellationToken);
        if (!generarOtp.Exitoso)
            throw new ReglaNegocioException($"Fallo la generacion del OTP en ECLISOFT: {generarOtp.Mensaje}");

        var otp = autenticacion.Datos.Otp;

        var credencialFirmarDocumento = credenciales[IdentificadorFirmarDocumento]!;

        // La posicion de firma siempre se toma de la configuracion de la Entidad, no del request.
        var posicionFirma = entidad.PosicionFirma;

        // La pagina si proviene del request, con el valor persistido como respaldo.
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

        var credencialConsultarDocumentoFirmado = credenciales[IdentificadorConsultarDocumentoFirmado]!;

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

        // SignUuid es el signuuid de ECLISOFT de ESTA firma (no el de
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

    private static FirmarSolicitudRespuestaDto MapearRespuesta(SolicitudEntidad solicitud) => new()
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
    /// Nombre del archivo firmado: el nombre del documento firmado varia segun el tipo de Entidad.
    /// Con mas de un documento se agrega el sufijo <c>-{numero}</c> (numero desde 1) para que
    /// cada documento tenga un nombre unico en el Gestor Documental (LEMFiles), que reemplaza el archivo con el
    /// mismo nombre. Con un solo documento el nombre no cambia. Documentos Regulatorios conserva su
    /// <c>{contador}</c> original (ya era unico por documento) y no lleva sufijo.
    /// </summary>
    private static string ObtenerNombreArchivo(EntidadFirmaEntidad entidad, FirmarSolicitudSolicitudDto solicitud, int contador, int totalDocumentos)
    {
        var sufijo = totalDocumentos > 1 ? $"-{contador + 1}" : string.Empty;

        if (entidad.Codigo is CodigosCatalogo.Entidades.RolPago or CodigosCatalogo.Entidades.FormularioEmpleados)
            return $"{solicitud.Codigo}{sufijo}";

        if (entidad.Codigo == CodigosCatalogo.Entidades.DocumentosRegulatorios)
        {
            var fecha = FechaEcuador.Ahora.ToString("yyyyMMddHHmmss");
            return $"{solicitud.Identificacion} - {entidad.Descripcion?.ToUpper()} {FechaEcuador.Ahora.Year} - {fecha}{contador}";
        }

        if (entidad.Codigo == CodigosCatalogo.Entidades.Fianzas)
        {
            var fecha = FechaEcuador.Ahora.ToString("dd/MM/yyyy");
            return $"{solicitud.Identificacion} INFORMACION BASICA CLIENTE {fecha}{sufijo}";
        }

        if (entidad.Codigo == CodigosCatalogo.Entidades.Finiquito)
        {
            var fecha = FormatearFecha(FechaEcuador.Ahora);
            return $"{solicitud.Identificacion} - {solicitud.Codigo} - {entidad.Descripcion?.ToUpper()} - {fecha}{sufijo}";
        }

        var fechaDefecto = FormatearFecha(FechaEcuador.Ahora);
        return $"{solicitud.Identificacion} - {entidad.Descripcion?.ToUpper()} - {fechaDefecto}{sufijo}";
    }

    /// <summary>
    /// Retorna "{MES EN ESPANOL} {ANIO}" (ej. "ENERO 2025").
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
