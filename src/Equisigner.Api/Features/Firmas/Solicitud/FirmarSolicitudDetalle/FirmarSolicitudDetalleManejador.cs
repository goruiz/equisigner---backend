using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

/// <summary>
/// Equivalente a <c>Modelos/SolicitudDetalle.cs::Firmar</c> (<c>Gestion/Solicitud/Detalle/Firmar</c>):
/// firma en ECLISOFT los documentos de un detalle de solicitud y persiste un nuevo
/// <see cref="SolicitudDetalleEntidad"/> firmado bajo la solicitud maestra, con sus documentos firmados.
/// </summary>
public class FirmarSolicitudDetalleManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<FirmarSolicitudDetalleSolicitudDto> validador,
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    SubirDocumentoGestorDocumentalManejador subirDocumentoGestorDocumentalManejador,
    EnviarNotificacionSolicitudManejador enviarNotificacionSolicitudManejador,
    ILogger<FirmarSolicitudDetalleManejador> logger,
    IAlmacenDocumentos almacenDocumentos)
{
    private const string IdentificadorAutenticacion = "ECLISOFTAUTENTICACION";
    private const string IdentificadorAutenticacionOtp = "ECLISOFTAUTENTICACIONOTP";
    private const string IdentificadorCrearSolicitud = "ECLISOFTCREARSOLICITUD";
    private const string IdentificadorSubirDocumento = "ECLISOFTSUBIRDOCUMENTO";
    private const string IdentificadorSubirImagen = "ECLISOFTSUBIRIMAGEN";
    private const string IdentificadorGenerarOtp = "ECLISOFTGENERAROTP";
    private const string IdentificadorFirmarDocumento = "ECLISOFTFIRMARDOCUMENTO";
    private const string IdentificadorConsultarDocumentoFirmado = "ECLISOFTCONSULTARDOCUMENTOFIRMADO";

    // Equivalente a Constantes.PosicionesFirma.Lista del legacy: 3 columnas x 9 filas, orden 1..27.
    private static readonly int[] FilasY1 = [750, 660, 570, 480, 390, 300, 210, 120, 30];
    private static readonly int[] ColumnasX = [10, 200, 400];

    public async Task<FirmarSolicitudDetalleRespuestaDto> EjecutarAsync(FirmarSolicitudDetalleSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultadoValidacion = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultadoValidacion.IsValid)
            throw new ValidacionAppException(resultadoValidacion.Errors);

        await using var control = await ControlIntentoFirma.AdquirirAsync(fabricaContexto, "Detalle", solicitud.Guid, cancellationToken);
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = await dbContext.EntidadesFirma
            .FirstOrDefaultAsync(e => e.Id == solicitud.Entidad, cancellationToken)
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        var detalleOrigen = await dbContext.SolicitudesDetalle
            .FirstOrDefaultAsync(d => d.Id == solicitud.Guid, cancellationToken)
            ?? throw new NotFoundAppException("SolicitudDetalle", solicitud.Guid);

        var detalleFirmado = await dbContext.SolicitudesDetalle
            .Where(d => d.IdDependiente == solicitud.Guid
                && d.SolicitudId == solicitud.GuidMaestro
                && d.Identificacion == solicitud.Identificacion
                && d.Estado != null && d.Estado.IdLegacy == ConstantesLegacy.Estados.Firmado)
            .OrderByDescending(d => d.FechaIngreso)
            .ThenByDescending(d => d.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var intentoExistente = await ControlIntentoFirma.VerificarAsync(dbContext, "Detalle", solicitud.Guid, detalleFirmado?.Id, cancellationToken);

        if (detalleFirmado is not null)
        {
            if (string.IsNullOrWhiteSpace(detalleFirmado.SignUuid))
                throw new ReglaNegocioException("El detalle firmado no tiene SignUuid; requiere revision manual.");

            var documentosFirmados = await dbContext.Documentos
                .Where(d => d.SolicitudDetalleId == detalleFirmado.Id)
                .ToListAsync(cancellationToken);
            ControlIntentoFirma.VerificarResultado(intentoExistente, detalleFirmado.SignUuid, detalleFirmado.DocId, documentosFirmados.Count);
            await DocumentosFirmaUtilitario.LeerDocumentosAsync(documentosFirmados, almacenDocumentos, cancellationToken);
            return CrearRespuesta(detalleFirmado);
        }

        var estadoFirmadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Firmado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (estadoFirmadoId == Guid.Empty)
            throw new ReglaNegocioException("No se encontro el estado Firmado.");

        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.Identificacion == solicitud.Identificacion, cancellationToken);

        var (archivosFirmados, signUuid, docId, intento) = await FirmarEnEclisoftAsync(dbContext, entidad, solicitud, cliente, cancellationToken);

        detalleOrigen.SolicitudValida = 1;

        var nuevoDetalle = new SolicitudDetalleEntidad
        {
            Id = Guid.NewGuid(),
            SolicitudId = solicitud.GuidMaestro,
            EstadoId = estadoFirmadoId,
            IdDependiente = solicitud.Guid,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            EmailNotificantes = solicitud.EmailNotificantes,
            Celular = solicitud.Celular ?? string.Empty,
            FechaIngreso = FechaEcuador.Ahora,
            FechaVigencia = FechaEcuador.Ahora.AddMonths(entidad.MesesVigencia),
            IngresoGestorDocumental = solicitud.IngresoGestorDocumental,
            SignUuid = signUuid,
            DocId = docId,
            UrlFirma = string.Empty,
            MotivoRechazo = string.Empty,
            SolicitudValida = 0,
            Usuario = solicitud.Usuario,
            Orden = int.Parse(solicitud.Orden)
        };

        dbContext.SolicitudesDetalle.Add(nuevoDetalle);

        var documentosNuevos = new List<DocumentoEntidad>();
        for (var i = 0; i < archivosFirmados.Count; i++)
        {
            var documentoNuevo = new DocumentoEntidad
            {
                Id = Guid.NewGuid(),
                SolicitudDetalleId = nuevoDetalle.Id,
                Nombre = $"{solicitud.Identificacion} - {entidad.Descripcion?.ToUpper()} - {i + 1}",
                Extension = ".pdf",
                Tipo = "application/pdf",
                FechaCreacion = FechaEcuador.Ahora
            };
            await documentoNuevo.GuardarContenidoAsync(almacenDocumentos, nuevoDetalle.Id, archivosFirmados[i], cancellationToken);
            documentosNuevos.Add(documentoNuevo);
        }

        dbContext.Documentos.AddRange(documentosNuevos);
        intento.ResultadoId = nuevoDetalle.Id;
        intento.FechaFinalizacion = FechaEcuador.Ahora;
        await using (var transaccion = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }

        if (entidad.SubirGestorDocumental == 1)
        {
            var nombreCliente = cliente is not null
                ? $"{cliente.Nombres} {cliente.ApellidoPaterno} {cliente.ApellidoMaterno}".Trim()
                : string.Empty;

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

                    var (exitoso, mensaje) = await subirDocumentoGestorDocumentalManejador.EjecutarAsync(
                        entidad, documentoGestor, entidad.IdLegacy ?? 0, cancellationToken);

                    if (!exitoso)
                    {
                        logger.LogWarning("Fallo la subida al Gestor Documental para el detalle {Guid}: {Mensaje}", nuevoDetalle.Id, mensaje);
                        continue;
                    }

                    nuevoDetalle.IngresoGestorDocumental = 1;
                    nuevoDetalle.DescripcionIngresoGestorDocumental = mensaje;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error subiendo al Gestor Documental para el detalle {Guid}: {Message}", nuevoDetalle.Id, ex.Message);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        try
        {
            await enviarNotificacionSolicitudManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
            {
                SolicitudId = solicitud.GuidMaestro,
                EntidadId = entidad.Id,
                Identificacion = solicitud.Identificacion,
                Email = solicitud.Email,
                EmailNotificantes = solicitud.EmailNotificantes,
                Codigo = solicitud.Codigo,
                UrlFirma = string.Empty,
                IdentificadorPlantilla = "PLANTILLACORREOELECTRONICOFIRMADO",
                Archivos = archivosFirmados
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error enviando notificacion de firma para el detalle {Guid}: {Message}", nuevoDetalle.Id, ex.Message);
        }

        return CrearRespuesta(nuevoDetalle);
    }

    private static FirmarSolicitudDetalleRespuestaDto CrearRespuesta(SolicitudDetalleEntidad detalle) => new()
    {
        Codigo = 200,
        Mensaje = "Exito",
        Datos = new FirmarSolicitudDetalleDatosDto
        {
            Id = detalle.Id,
            SolicitudId = detalle.SolicitudId,
            EstadoId = detalle.EstadoId,
            IdDependiente = detalle.IdDependiente,
            Identificacion = detalle.Identificacion,
            Email = detalle.Email,
            Celular = detalle.Celular,
            FechaIngreso = detalle.FechaIngreso,
            FechaVigencia = detalle.FechaVigencia,
            IngresoGestorDocumental = detalle.IngresoGestorDocumental,
            DescripcionIngresoGestorDocumental = detalle.DescripcionIngresoGestorDocumental,
            SignUuid = detalle.SignUuid,
            DocId = detalle.DocId,
            SolicitudValida = detalle.SolicitudValida,
            Orden = detalle.Orden
        }
    };

    private static string ObtenerPosicion(int orden)
    {
        var indice = orden - 1;
        var x = ColumnasX[indice % 3];
        var y = FilasY1[indice / 3];
        var ancho = indice % 3 == 0 ? 140 : 140;
        return $"{x},{y},{x + ancho},{y + 60}";
    }

    private async Task<(List<byte[]> Archivos, string SignUuid, string DocId, IntentoFirmaEntidad Intento)> FirmarEnEclisoftAsync(
        Equisigner.Infrastructure.Persistence.BddEquisignerContext dbContext,
        Equisigner.Features.Firmas.Entidad.EntidadFirmaEntidad entidad,
        FirmarSolicitudDetalleSolicitudDto solicitud,
        Equisigner.Features.Firmas.Cliente.ClienteEntidad? cliente,
        CancellationToken cancellationToken)
    {
        var documentos = await dbContext.Documentos
            .Where(d => d.SolicitudDetalleId == solicitud.Guid)
            .ToListAsync(cancellationToken);
        var contenidos = await DocumentosFirmaUtilitario.LeerDocumentosAsync(documentos, almacenDocumentos, cancellationToken);

        var idAutenticacion = solicitud.VerificacionOTP == 1 ? IdentificadorAutenticacionOtp : IdentificadorAutenticacion;
        var credencialAutenticacion = await BuscarCredencialAsync(idAutenticacion, cancellationToken);

        var autenticacion = await eclisoftClient.AutenticarAsync(
            credencialAutenticacion.Url ?? string.Empty,
            credencialAutenticacion.Usuario ?? string.Empty,
            credencialAutenticacion.Contrasena ?? string.Empty,
            cancellationToken);

        if (!autenticacion.Exitoso || string.IsNullOrEmpty(autenticacion.Datos?.IdToken))
            throw new ReglaNegocioException($"Fallo la autenticacion en ECLISOFT: {autenticacion.Mensaje}");

        autenticacion.Datos.Otp = credencialAutenticacion.Otp;
        var token = autenticacion.Datos.IdToken;

        var credencialCrearSolicitud = await BuscarCredencialAsync(IdentificadorCrearSolicitud, cancellationToken);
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

        var intento = await ControlIntentoFirma.IniciarAsync(dbContext, "Detalle", solicitud.Guid, solicitud.GuidMaestro, solicitud.Identificacion, cancellationToken);
        var crearSolicitud = await eclisoftClient.CrearSolicitudAsync(credencialCrearSolicitud.Url ?? string.Empty, token, clienteEclisoft, cancellationToken);
        if (!crearSolicitud.Exitoso || !crearSolicitud.Datos.HasValue || crearSolicitud.Datos.Value <= 0)
            throw new ReglaNegocioException($"No se obtuvo un identificador valido de ECLISOFT; requiere conciliacion manual. {crearSolicitud.Mensaje}");

        var signUuid = crearSolicitud.Datos.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        intento.SignUuid = signUuid;
        await dbContext.SaveChangesAsync(cancellationToken);

        var credencialSubirDocumento = await BuscarCredencialAsync(IdentificadorSubirDocumento, cancellationToken);

        var idsDocumentosEclisoft = new Dictionary<Guid, string>();
        foreach (var documento in documentos)
        {
            var subida = await eclisoftClient.SubirDocumentoAsync(
                credencialSubirDocumento.Url ?? string.Empty,
                signUuid,
                token,
                $"{documento.Nombre}.{documento.Extension}",
                contenidos[documento.Id],
                cancellationToken);

            if (!subida.Exitoso)
                throw new ReglaNegocioException($"Fallo la subida del documento '{documento.Nombre}' en ECLISOFT: {subida.Mensaje}");
            if (string.IsNullOrWhiteSpace(subida.Datos))
                throw new ReglaNegocioException($"ECLISOFT no retorno un id valido para el documento '{documento.Nombre}' subido.");

            idsDocumentosEclisoft[documento.Id] = subida.Datos;
        }

        if (idsDocumentosEclisoft.Values.Distinct(StringComparer.Ordinal).Count() != documentos.Count)
            throw new ReglaNegocioException("ECLISOFT devolvio identificadores de documentos repetidos; requiere conciliacion manual.");

        var credencialSubirImagen = await BuscarCredencialAsync(IdentificadorSubirImagen, cancellationToken);
        var nombreFirmante = !string.IsNullOrWhiteSpace(solicitud.Nombre) ? solicitud.Nombre : cliente?.Nombres ?? string.Empty;
        var textoQr = $"Identificación: {solicitud.Identificacion}\n" +
            $"Nombre: {nombreFirmante}\n" +
            $"Correo Electrónico: {solicitud.Email}\n" +
            $"Fecha Firma: {FechaEcuador.Ahora:yyyy-MM-dd}";

        var subidaImagen = await eclisoftClient.SubirImagenAsync(credencialSubirImagen.Url ?? string.Empty, signUuid, token, GenerarQrUtilitario.Generar(textoQr), "qr.png", cancellationToken);
        if (!subidaImagen.Exitoso)
            throw new ReglaNegocioException($"Fallo la subida de la imagen QR en ECLISOFT: {subidaImagen.Mensaje}");

        var credencialGenerarOtp = await BuscarCredencialAsync(IdentificadorGenerarOtp, cancellationToken);
        var generarOtp = await eclisoftClient.GenerarOtpAsync(credencialGenerarOtp.Url ?? string.Empty, signUuid, token, cancellationToken);
        if (!generarOtp.Exitoso)
            throw new ReglaNegocioException($"Fallo la generacion del OTP en ECLISOFT: {generarOtp.Mensaje}");

        var credencialFirmar = await BuscarCredencialAsync(IdentificadorFirmarDocumento, cancellationToken);

        // Legacy: la posicion se obtiene de la tabla por Orden y la pagina proviene del request.
        var posicion = ObtenerPosicion(int.Parse(solicitud.Orden));
        var pagina = !string.IsNullOrWhiteSpace(solicitud.Pagina) ? solicitud.Pagina : "0";

        var posiciones = documentos
            .Where(d => idsDocumentosEclisoft.ContainsKey(d.Id))
            .Select(d => new EclisoftDocumentoFirmaDto
            {
                Id = idsDocumentosEclisoft[d.Id],
                Posicion = posicion,
                Pagina = pagina
            })
            .ToList();

        var firmar = await eclisoftClient.FirmarDocumentoAsync(credencialFirmar.Url ?? string.Empty, signUuid, token, autenticacion.Datos.Otp, posiciones, cancellationToken);
        if (!firmar.Exitoso)
            throw new ReglaNegocioException($"Fallo la firma del documento en ECLISOFT: {firmar.Mensaje}");

        var credencialConsultar = await BuscarCredencialAsync(IdentificadorConsultarDocumentoFirmado, cancellationToken);
        var idsDocumentos = posiciones.Select(p => p.Id).ToList();
        var firmadosBase64 = await eclisoftClient.ConsultarDocumentoFirmadoAsync(credencialConsultar.Url ?? string.Empty, signUuid, token, idsDocumentos, cancellationToken);

        var archivos = firmadosBase64.Select(Convert.FromBase64String).ToList();
        if (archivos.Count != documentos.Count || archivos.Any(archivo => archivo.Length == 0))
            throw new ReglaNegocioException("ECLISOFT no devolvio todos los documentos firmados con contenido; requiere conciliacion manual.");
        var docId = System.Text.Json.JsonSerializer.Serialize(idsDocumentos);

        return (archivos, signUuid, docId, intento);
    }

    private async Task<CatalogoCredencialEntidad> BuscarCredencialAsync(string identificador, CancellationToken cancellationToken)
        => await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(identificador, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{identificador}' en el catalogo.");
}
