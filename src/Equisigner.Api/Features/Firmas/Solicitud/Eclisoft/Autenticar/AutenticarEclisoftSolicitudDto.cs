namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Autenticar;

public class AutenticarEclisoftSolicitudDto
{
    /// <summary>Si es true usa la credencial de autenticacion con flujo OTP; caso contrario, la autenticacion estandar.</summary>
    public bool ConOtp { get; set; }
}
