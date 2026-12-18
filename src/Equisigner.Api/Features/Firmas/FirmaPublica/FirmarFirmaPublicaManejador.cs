using System.Text.RegularExpressions;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>
/// Firma desde la página pública. El cliente solo envía lo que decide (aceptación y, si aplica, el OTP): el resto de datos que exige
/// <see cref="FirmarSolicitudManejador"/> (identificación, correo, entidad...) se toma de la solicitud almacenada, de modo que
/// el navegador nunca los recibe completos ni puede alterarlos. La firma real la ejecuta el flujo existente sin modificaciones.
/// </summary>
public partial class FirmarFirmaPublicaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ResolverFirmaPublicaManejador resolver,
    FirmarSolicitudManejador firmar)
{
    [GeneratedRegex(@"^\d{4,8}$")]
    private static partial Regex PatronOtp();

    public async Task<FirmaPublicaResultadoDto> EjecutarAsync(Guid guid, FirmarFirmaPublicaSolicitudDto cuerpo, CancellationToken cancellationToken = default)
    {
        if (!cuerpo.AceptaTerminos)
            throw new ValidacionAppException("Debe confirmar que revisó el documento para poder firmar.");

        ContextoFirmaPublica contexto;
        await using (var db = await fabricaContexto.CrearDbContextEquisignerAsync())
            contexto = await resolver.EjecutarAsync(db, guid, cancellationToken);

        // Firmada se admite: el flujo existente es idempotente y devuelve el resultado previo (reintento tras perder la respuesta).
        if (contexto.Estado is not (EstadoFirmaPublica.Pendiente or EstadoFirmaPublica.Firmada))
            throw new ReglaNegocioException(ResolverFirmaPublicaManejador.MensajeNoDisponible(contexto.Estado));

        if (contexto.Estado == EstadoFirmaPublica.Pendiente && contexto.RequiereOtp && !PatronOtp().IsMatch(cuerpo.Otp ?? string.Empty))
            throw new ValidacionAppException("Ingrese el código de verificación (de 4 a 8 dígitos).");

        var respuesta = await firmar.EjecutarAsync(ConstruirSolicitudFirma(contexto, cuerpo), cancellationToken);

        return new FirmaPublicaResultadoDto
        {
            Estado = EstadoFirmaPublica.Firmada,
            FechaResultado = respuesta.Datos?.FechaIngreso,
            Mensaje = "El documento fue firmado correctamente."
        };
    }

    /// <summary>Arma el DTO del flujo de firma existente a partir de la solicitud almacenada.</summary>
    public static FirmarSolicitudSolicitudDto ConstruirSolicitudFirma(ContextoFirmaPublica contexto, FirmarFirmaPublicaSolicitudDto cuerpo)
    {
        var raiz = contexto.Raiz;
        var nombre = contexto.Cliente is null
            ? null
            : string.Join(' ', new[] { contexto.Cliente.Nombres, contexto.Cliente.ApellidoPaterno, contexto.Cliente.ApellidoMaterno }
                .Where(p => !string.IsNullOrWhiteSpace(p)));

        return new FirmarSolicitudSolicitudDto
        {
            Guid = raiz.Id,
            Entidad = raiz.EntidadId,
            VerificacionOTP = contexto.RequiereOtp ? 1 : 0,
            Codigo = raiz.Codigo,
            Nombre = nombre,
            Identificacion = raiz.Identificacion,
            Email = raiz.Email,
            EmailNotificantes = raiz.EmailNotificantes,
            Celular = raiz.Celular,
            OTP = contexto.RequiereOtp ? cuerpo.Otp : null
        };
    }
}
