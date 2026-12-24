using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Entidad;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Infrastructure.Persistence.Desarrollo;

/// <summary>Credenciales de ECLISOFT para el entorno local (sección <c>Desarrollo:FirmaLocal:Eclisoft</c>).</summary>
public sealed class FirmaLocalEclisoftOpciones
{
    /// <summary>Base de las URL por defecto; coincide con <c>tools/EclisoftSimulado</c>. Para ECLISOFT real, defina <see cref="Urls"/>.</summary>
    public string BaseUrl { get; set; } = "http://localhost:5290";

    /// <summary>Usuario/contraseña de autenticación. Para ECLISOFT real provéalos por user-secrets o variables de entorno.</summary>
    public string Usuario { get; set; } = "simulador";
    public string Contrasena { get; set; } = "simulador";

    /// <summary>OTP fijo que el flujo usa al firmar (se guarda en <c>Otp</c> de la credencial de autenticación).</summary>
    public string Otp { get; set; } = "123456";

    /// <summary>
    /// URL completas por operación, que sustituyen a las derivadas de <see cref="BaseUrl"/>. Claves: Autenticacion, CrearSolicitud,
    /// SubirDocumento, SubirImagen, GenerarOtp, FirmarDocumento, ConsultarDocumentoFirmado. Las operaciones con identificador
    /// (todas menos las dos primeras) deben terminar en <c>/</c>, porque el código les concatena el signuuid.
    /// </summary>
    public Dictionary<string, string> Urls { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Servidor SMTP para el envío de correos (sección <c>Desarrollo:FirmaLocal:Smtp</c>). Requiere TLS (el código fuerza <c>EnableSsl</c>).</summary>
public sealed class FirmaLocalSmtpOpciones
{
    public string Host { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    public string Usuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Dirección del remitente; si está vacía se usa <see cref="Usuario"/>.</summary>
    public string Remitente { get; set; } = string.Empty;
}

/// <summary>Opciones de la siembra para probar la firma en local (sección <c>Desarrollo:FirmaLocal</c>).</summary>
public sealed class FirmaLocalOpciones
{
    /// <summary>Activa la siembra de credenciales, plantillas y entidades de prueba. Solo tiene efecto en Development.</summary>
    public bool Habilitado { get; set; }

    /// <summary>
    /// Si es <c>true</c> (por defecto), la API arranca sola <c>tools/EclisoftSimulado</c> al iniciar, salvo que se use un ECLISOFT real
    /// (<c>Eclisoft:Urls</c>) o ya haya un simulador escuchando. Póngalo en <c>false</c> para iniciarlo a mano.
    /// </summary>
    public bool IniciarSimulador { get; set; } = true;

    /// <summary>Base del enlace de firma (credencial <c>EQUISIGNERFIRMASIMPLE</c>): la página pública de firma del frontend.</summary>
    public string UrlPaginaFirma { get; set; } = "http://localhost:4200/firmar/";

    /// <summary>Si es <c>true</c>, actualiza las credenciales y plantillas ya existentes con los valores de configuración. Por defecto solo inserta las que faltan.</summary>
    public bool Sobrescribir { get; set; }

    public FirmaLocalEclisoftOpciones Eclisoft { get; set; } = new();
    public FirmaLocalSmtpOpciones Smtp { get; set; } = new();
}

/// <summary>
/// Siembra idempotente, SOLO en Development, de lo necesario para firmar y enviar correos en local: credenciales de ECLISOFT
/// (por defecto apuntando al simulador), credencial SMTP (solo si se configuró un host), las cinco plantillas de correo y dos entidades de
/// prueba (sin y con OTP). Los secretos se leen de configuración (user-secrets / variables de entorno), nunca del repositorio.
/// </summary>
public static class SembradoFirmaLocal
{
    public const string DescripcionAplicacion = "Pruebas de firma local";
    public const string CodigoEntidadSinOtp = "PRUEBA_SIN_OTP";
    public const string CodigoEntidadConOtp = "PRUEBA_CON_OTP";

    private static readonly string[] OperacionesConSignUuid = ["SubirDocumento", "SubirImagen", "GenerarOtp", "FirmarDocumento", "ConsultarDocumentoFirmado"];

    /// <summary>Siembra credenciales, plantillas y entidades de prueba.</summary>
    public static async Task<int> SembrarAsync(BddEquisignerContext db, FirmaLocalOpciones opciones, ILogger logger = null)
    {
        var cambios = 0;
        cambios += await SembrarEclisoftAsync(db, opciones);
        cambios += await SembrarSmtpAsync(db, opciones, logger);
        cambios += await SembrarPlantillasAsync(db, opciones);
        cambios += await SembrarEntidadesAsync(db);
        logger?.LogInformation("Siembra de firma local aplicada ({Cambios} registros nuevos o actualizados).", cambios);
        return cambios;
    }

    /// <summary>URL de cada operación de ECLISOFT: la definida en <c>Urls</c> o, si no, la derivada de <c>BaseUrl</c> (formato del simulador).</summary>
    public static string UrlEclisoft(FirmaLocalEclisoftOpciones eclisoft, string operacion)
    {
        string url;
        if (eclisoft.Urls.TryGetValue(operacion, out var personalizada) && !string.IsNullOrWhiteSpace(personalizada))
            url = personalizada.Trim();
        else
        {
            var baseUrl = eclisoft.BaseUrl.Trim().TrimEnd('/');
            url = operacion switch
            {
                "Autenticacion" => baseUrl + "/eclisoft/auth",
                "CrearSolicitud" => baseUrl + "/eclisoft/solicitud",
                "SubirDocumento" => baseUrl + "/eclisoft/documento/",
                "SubirImagen" => baseUrl + "/eclisoft/imagen/",
                "GenerarOtp" => baseUrl + "/eclisoft/otp/",
                "FirmarDocumento" => baseUrl + "/eclisoft/firmar/",
                "ConsultarDocumentoFirmado" => baseUrl + "/eclisoft/consulta/",
                _ => throw new ArgumentOutOfRangeException(nameof(operacion), operacion, "Operación de ECLISOFT desconocida.")
            };
        }

        if (OperacionesConSignUuid.Contains(operacion, StringComparer.OrdinalIgnoreCase) && !url.EndsWith('/'))
            url += "/";
        return url;
    }

    private static async Task<int> SembrarEclisoftAsync(BddEquisignerContext db, FirmaLocalOpciones o)
    {
        var e = o.Eclisoft;
        var cambios = 0;
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTAUTENTICACION", UrlEclisoft(e, "Autenticacion"), usuario: e.Usuario, contrasena: e.Contrasena, otp: e.Otp);
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTAUTENTICACIONOTP", UrlEclisoft(e, "Autenticacion"), usuario: e.Usuario, contrasena: e.Contrasena, otp: e.Otp);
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTCREARSOLICITUD", UrlEclisoft(e, "CrearSolicitud"));
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTSUBIRDOCUMENTO", UrlEclisoft(e, "SubirDocumento"));
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTSUBIRIMAGEN", UrlEclisoft(e, "SubirImagen"));
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTGENERAROTP", UrlEclisoft(e, "GenerarOtp"));
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTFIRMARDOCUMENTO", UrlEclisoft(e, "FirmarDocumento"));
        cambios += await UpsertCredencialAsync(db, o, "ECLISOFTCONSULTARDOCUMENTOFIRMADO", UrlEclisoft(e, "ConsultarDocumentoFirmado"));

        var urlPagina = o.UrlPaginaFirma.Trim();
        if (!urlPagina.EndsWith('/'))
            urlPagina += "/";
        cambios += await UpsertCredencialAsync(db, o, "EQUISIGNERFIRMASIMPLE", urlPagina);
        return cambios;
    }

    private static async Task<int> SembrarSmtpAsync(BddEquisignerContext db, FirmaLocalOpciones o, ILogger logger)
    {
        var s = o.Smtp;
        if (string.IsNullOrWhiteSpace(s.Host))
        {
            logger?.LogInformation("Desarrollo:FirmaLocal:Smtp:Host no está configurado: no se siembra ENVIOCORREOELECTRONICO. Los correos usan la sección Smtp (Smtp:Contrasena = API key); si tampoco está completa no se enviarán (el flujo de firma continúa). Ver docs/PRUEBA_FIRMA_LOCAL.md.");
            return 0;
        }

        return await UpsertCredencialAsync(db, o, "ENVIOCORREOELECTRONICO", s.Host.Trim(),
            token: s.Puerto.ToString(System.Globalization.CultureInfo.InvariantCulture),
            usuario: s.Usuario, contrasena: s.Contrasena,
            otp: string.IsNullOrWhiteSpace(s.Remitente) ? s.Usuario : s.Remitente);
    }

    private static async Task<int> SembrarPlantillasAsync(BddEquisignerContext db, FirmaLocalOpciones o)
    {
        var cambios = 0;
        foreach (var (identificador, titulo) in new[]
                 {
                     ("PLANTILLACORREOELECTRONICOSOLICITUD", "Solicitud de firma"),
                     ("PLANTILLACORREOELECTRONICOFIRMADO", "Documento firmado"),
                     ("PLANTILLACORREOELECTRONICORECHAZADO", "Solicitud rechazada"),
                     ("PLANTILLACORREOELECTRONICONOTIFICANTES", "Notificación de solicitud"),
                     ("PLANTILLACORREOELECTRONICONOTIFICANTESEXITO", "Confirmación de firma")
                 })
        {
            cambios += await UpsertCredencialAsync(db, o, identificador, url: null, plantilla: PlantillaHtml(identificador, titulo));
        }
        return cambios;
    }

    /// <summary>
    /// HTML genérico de prueba. Marcadores que reemplaza el código al enviar: [NOMBRECLIENTE], [ENTIDAD], [DETALLE] (texto de la entidad),
    /// [LINK] (enlace de firma; vacío en firmado/rechazado), [EMAIL] y [EMAILSOLICITANTE] (destinatario), [USUARIO] (código de la solicitud).
    /// </summary>
    public static string PlantillaHtml(string identificador, string titulo)
    {
        var boton = identificador.EndsWith("SOLICITUD", StringComparison.Ordinal) || identificador.EndsWith("NOTIFICANTES", StringComparison.Ordinal)
            ? "<p style=\"margin:24px 0\"><a href=\"[LINK]\" style=\"background:#0f766e;color:#ffffff;padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block\">Revisar y firmar</a></p><p style=\"font-size:12px;color:#6b7280\">Si el botón no funciona, copie este enlace: [LINK]</p>"
            : string.Empty;

        return $"""
            <!DOCTYPE html>
            <html lang="es">
            <body style="margin:0;padding:24px;background:#f3f4f6;font-family:Arial,Helvetica,sans-serif;color:#111827">
              <div style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:8px;padding:28px">
                <h2 style="margin:0 0 16px">{titulo}</h2>
                <p>Estimado/a <strong>[NOMBRECLIENTE]</strong>:</p>
                <p>[DETALLE]</p>
                <p>Proceso: <strong>[ENTIDAD]</strong><br />Referencia: [USUARIO]</p>
                {boton}
                <hr style="border:none;border-top:1px solid #e5e7eb;margin:24px 0" />
                <p style="font-size:12px;color:#6b7280">Mensaje enviado a [EMAIL] (plantilla de prueba de desarrollo; destinatario: [EMAILSOLICITANTE]).</p>
              </div>
            </body>
            </html>
            """;
    }

    private static async Task<int> SembrarEntidadesAsync(BddEquisignerContext db)
    {
        var cambios = 0;
        var aplicacion = await db.Aplicaciones.FirstOrDefaultAsync(a => a.Descripcion == DescripcionAplicacion);
        if (aplicacion is null)
        {
            aplicacion = new AplicacionEntidad
            {
                Id = Guid.NewGuid(), Descripcion = DescripcionAplicacion, FechaCreacion = FechaEcuador.Ahora
            };
            db.Aplicaciones.Add(aplicacion);
            cambios++;
        }

        foreach (var (codigo, descripcion, otp) in new[]
                 {
                     (CodigoEntidadSinOtp, "Contrato de prueba", 0),
                     (CodigoEntidadConOtp, "Contrato de prueba con OTP", 1)
                 })
        {
            if (await db.EntidadesFirma.AnyAsync(e => e.Codigo == codigo))
                continue;

            db.EntidadesFirma.Add(new EntidadFirmaEntidad
            {
                Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Codigo = codigo, Descripcion = descripcion,
                MesesVigencia = 1, Otp = otp, PosicionFirma = "10, 10, 150, 59", SubirGestorDocumental = 0,
                TextoContenido = "Se ha generado una solicitud de firma electrónica. Revise el documento y fírmelo desde el enlace.",
                TextoAceptacion = "Su documento fue firmado correctamente. Adjuntamos una copia firmada.",
                TextoRechazo = "Registramos el rechazo de la solicitud de firma.",
                TextoExpirado = "La solicitud de firma venció.",
                FechaCreacion = FechaEcuador.Ahora
            });
            cambios++;
        }

        await db.SaveChangesAsync();
        return cambios;
    }

    private static async Task<int> UpsertCredencialAsync(BddEquisignerContext db, FirmaLocalOpciones o, string identificador, string url,
        string token = null, string usuario = null, string contrasena = null, string otp = null, string plantilla = null)
    {
        var existente = await db.CatalogoCredenciales.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Identificador == identificador);
        if (existente is null)
        {
            db.CatalogoCredenciales.Add(new CatalogoCredencialEntidad
            {
                Id = Guid.NewGuid(), Identificador = identificador, Url = url, Token = token, Usuario = usuario, Contrasena = contrasena,
                Otp = otp, PlantillaHtml = plantilla, Entorno = "Desarrollo local", Activo = true, FechaCreacion = FechaEcuador.Ahora
            });
            await db.SaveChangesAsync();
            return 1;
        }

        if (!o.Sobrescribir)
            return 0;

        existente.Url = url;
        existente.Token = token;
        existente.Usuario = usuario;
        existente.Contrasena = contrasena;
        existente.Otp = otp;
        existente.PlantillaHtml = plantilla;
        existente.Activo = true;
        existente.EsEliminado = false;
        existente.FechaModificacion = FechaEcuador.Ahora;
        await db.SaveChangesAsync();
        return 1;
    }
}
