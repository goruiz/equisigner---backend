using Equisigner.Features.Firmas.CatalogoCredenciales;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>Una credencial de ECLISOFT que el flujo de firma necesita, con el paso en que se usa.</summary>
/// <param name="Identificador">Identificador en <c>CatalogoCredencial</c>.</param>
/// <param name="Paso">Dónde se usa (texto para el usuario).</param>
/// <param name="AgregaSignUuid">El código concatena el signuuid a la URL, así que debe terminar en <c>/</c>.</param>
/// <param name="EsAutenticacion">Lleva usuario, contraseña y OTP.</param>
public sealed record CredencialEclisoftRequerida(string Identificador, string Paso, bool AgregaSignUuid, bool EsAutenticacion = false);

/// <summary>Un hallazgo sobre una credencial. <see cref="EsError"/> impide firmar; si no, es solo una advertencia.</summary>
public sealed record ProblemaCredencialEclisoft(string Identificador, bool EsError, string Mensaje);

/// <summary>
/// Reglas puras (sin red ni base de datos) del flujo de firma con ECLISOFT: qué credenciales hacen falta, si están bien
/// configuradas, qué OTP se envía y cómo se nombra el PDF. Las usan el flujo de firma y el diagnóstico.
/// </summary>
public static class ReglasEclisoft
{
    public const string AutenticacionSinOtp = "ECLISOFTAUTENTICACION";
    public const string AutenticacionConOtp = "ECLISOFTAUTENTICACIONOTP";
    public const string CrearSolicitud = "ECLISOFTCREARSOLICITUD";
    public const string SubirDocumento = "ECLISOFTSUBIRDOCUMENTO";
    public const string SubirImagen = "ECLISOFTSUBIRIMAGEN";
    public const string GenerarOtp = "ECLISOFTGENERAROTP";
    public const string FirmarDocumento = "ECLISOFTFIRMARDOCUMENTO";
    public const string ConsultarDocumentoFirmado = "ECLISOFTCONSULTARDOCUMENTOFIRMADO";

    /// <summary>Las 8 credenciales del flujo normal de firma (las dos de autenticación; el flujo usa una según la entidad).</summary>
    public static readonly IReadOnlyList<CredencialEclisoftRequerida> Todas =
    [
        new(AutenticacionSinOtp, "Paso 1 - autenticar (entidades sin OTP)", AgregaSignUuid: false, EsAutenticacion: true),
        new(AutenticacionConOtp, "Paso 1 - autenticar (entidades con OTP)", AgregaSignUuid: false, EsAutenticacion: true),
        new(CrearSolicitud, "Paso 2 - crear solicitud", AgregaSignUuid: false),
        new(SubirDocumento, "Paso 3 - subir documento", AgregaSignUuid: true),
        new(SubirImagen, "Paso 4 - subir imagen QR", AgregaSignUuid: true),
        new(GenerarOtp, "Paso 5 - generar OTP", AgregaSignUuid: true),
        new(FirmarDocumento, "Paso 6 - firmar", AgregaSignUuid: true),
        new(ConsultarDocumentoFirmado, "Paso 7 - consultar documento firmado", AgregaSignUuid: true)
    ];

    /// <summary>Identificador de la credencial de autenticación que corresponde a la entidad.</summary>
    public static string IdentificadorAutenticacion(bool requiereOtp) => requiereOtp ? AutenticacionConOtp : AutenticacionSinOtp;

    /// <summary>Las 7 credenciales que usa una firma concreta (una sola de autenticación, según <paramref name="requiereOtp"/>).</summary>
    public static IEnumerable<CredencialEclisoftRequerida> ParaFirma(bool requiereOtp) =>
        Todas.Where(c => !c.EsAutenticacion || c.Identificador == IdentificadorAutenticacion(requiereOtp));

    /// <summary>
    /// Revisa cada credencial: que exista, que la URL sea absoluta y (si lleva signuuid) termine en <c>/</c>, y que la de
    /// autenticación tenga usuario y contraseña.
    /// </summary>
    public static List<ProblemaCredencialEclisoft> Validar(
        IEnumerable<CredencialEclisoftRequerida> requeridas,
        IReadOnlyDictionary<string, CatalogoCredencialEntidad?> credenciales)
    {
        var problemas = new List<ProblemaCredencialEclisoft>();
        foreach (var requerida in requeridas)
        {
            credenciales.TryGetValue(requerida.Identificador, out var credencial);
            if (credencial is null)
            {
                problemas.Add(new(requerida.Identificador, true, "No existe, está inactiva o está eliminada en Equisigner.CatalogoCredencial."));
                continue;
            }

            var url = credencial.Url?.Trim();
            if (string.IsNullOrEmpty(url))
                problemas.Add(new(requerida.Identificador, true, "La columna Url está vacía."));
            else if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                problemas.Add(new(requerida.Identificador, true, $"La Url no es una dirección http/https válida: '{url}'."));
            else if (requerida.AgregaSignUuid && !url.EndsWith('/'))
                problemas.Add(new(requerida.Identificador, true,
                    $"La Url debe terminar en '/' porque el código le agrega el signuuid (quedaría '{url}1001'): '{url}'."));

            if (requerida.EsAutenticacion)
            {
                if (string.IsNullOrWhiteSpace(credencial.Usuario))
                    problemas.Add(new(requerida.Identificador, true, "La columna Usuario está vacía."));
                if (string.IsNullOrWhiteSpace(credencial.Contrasena))
                    problemas.Add(new(requerida.Identificador, true, "La columna Contrasena está vacía."));
                if (string.IsNullOrWhiteSpace(credencial.Otp))
                    problemas.Add(new(requerida.Identificador, false,
                        "La columna Otp está vacía: al firmar se enviará el código que digite el cliente (y si no hay ninguno, la firma se rechaza)."));
            }
        }

        // Mezclar el simulador local con un Eclisoft real hace que la firma falle a mitad de camino.
        var destinos = requeridas
            .Select(r => credenciales.TryGetValue(r.Identificador, out var c) ? Host(c?.Url) : null)
            .Where(h => h is not null)
            .ToList();
        if (destinos.Any(EsLocal) && destinos.Any(h => !EsLocal(h)))
            problemas.Add(new("(todas)", true, "Hay credenciales que apuntan a localhost (simulador) y otras a un Eclisoft real: deben apuntar todas al mismo destino."));

        return problemas;
    }

    /// <summary>
    /// OTP que se envía en el paso de firma: el de la credencial (columna Otp) y, si está vacío, el que digitó el cliente.
    /// Devuelve <c>null</c> si no hay ninguno.
    /// </summary>
    public static string? ElegirOtp(string? otpCredencial, string? otpCliente)
    {
        if (!string.IsNullOrWhiteSpace(otpCredencial))
            return otpCredencial.Trim();
        return string.IsNullOrWhiteSpace(otpCliente) ? null : otpCliente.Trim();
    }

    /// <summary>Nombre del PDF para Eclisoft: <c>{nombre}.{ext}</c> sin doble punto aunque la extensión se guarde como <c>.pdf</c>.</summary>
    public static string NombreArchivo(string? nombre, string? extension)
    {
        var ext = (extension ?? string.Empty).Trim().TrimStart('.');
        if (ext.Length == 0)
            ext = "pdf";
        var baseNombre = string.IsNullOrWhiteSpace(nombre) ? "documento" : nombre.Trim();
        if (baseNombre.EndsWith("." + ext, StringComparison.OrdinalIgnoreCase))
            baseNombre = baseNombre[..^(ext.Length + 1)];
        return $"{baseNombre}.{ext}";
    }

    /// <summary>Indica si un dato del firmante es el relleno que deja la API cuando no se conocen los datos reales.</summary>
    public static bool EsRelleno(string? valor) => string.IsNullOrWhiteSpace(valor) || valor.Trim().All(c => c == '.');

    public static string? Host(string? url) => Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) ? uri.Host : null;

    public static bool EsLocal(string? host) =>
        host is not null && (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1" || host == "::1");
}
