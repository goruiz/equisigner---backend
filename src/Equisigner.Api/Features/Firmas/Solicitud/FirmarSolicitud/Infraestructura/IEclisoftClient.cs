namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>
/// Cliente de infraestructura para el servicio externo de firma electronica ECLISOFT,
/// equivalente al conjunto de metodos de Modelos/Firma.cs del legacy Equisigner
/// (Autenticar, CrearSolicitud, SubirDocumento, SubirImagen, GenerarOTP, FirmarDocumento,
/// ConsultarDocumentoFirmado). Aisla la integracion externa del Manejador de negocio,
/// segun la skill refactorizar-legacy.
/// </summary>
public interface IEclisoftClient
{
    /// <summary>Autentica contra ECLISOFT usando las credenciales de catalogo indicadas y retorna el id_token.</summary>
    Task<EclisoftResultadoDto<EclisoftAutenticacionDto>> AutenticarAsync(string url, string usuario, string contrasena, CancellationToken cancellationToken = default);

    /// <summary>Crea la solicitud de firma en ECLISOFT para el cliente indicado.</summary>
    Task<EclisoftResultadoDto<long?>> CrearSolicitudAsync(string url, string token, EclisoftClienteDto cliente, CancellationToken cancellationToken = default);

    /// <summary>Sube un documento (bytes) a la solicitud ECLISOFT identificada por signuuid.</summary>
    Task<EclisoftResultadoDto<string>> SubirDocumentoAsync(string url, string signuuid, string token, string nombreArchivo, byte[] contenido, CancellationToken cancellationToken = default);

    /// <summary>Sube la imagen QR (generada localmente) a la solicitud ECLISOFT identificada por signuuid.</summary>
    Task<EclisoftResultadoDto<string>> SubirImagenAsync(string url, string signuuid, string token, byte[] qrBytes, string nombreArchivo, CancellationToken cancellationToken = default);

    /// <summary>Solicita a ECLISOFT la generacion del OTP para la solicitud identificada por signuuid.</summary>
    Task<EclisoftResultadoDto<string>> GenerarOtpAsync(string url, string signuuid, string token, CancellationToken cancellationToken = default);

    /// <summary>Ejecuta la firma del documento en ECLISOFT con el OTP y las posiciones de firma indicadas.</summary>
    Task<EclisoftResultadoDto<string>> FirmarDocumentoAsync(string url, string signuuid, string token, string otp, List<EclisoftDocumentoFirmaDto> documentos, CancellationToken cancellationToken = default);

    /// <summary>Consulta los documentos firmados en ECLISOFT para la lista de ids indicada.</summary>
    Task<List<string>> ConsultarDocumentoFirmadoAsync(string url, string signuuid, string token, List<string> idsDocumentos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sube el documento y los datos del cliente a ECLISOFT Onboarding para iniciar una firma
    /// certificada, equivalente a <c>SolicitudREST.PostFormDataFileOnboarding</c> del legacy.
    /// </summary>
    Task<EclisoftResultadoDto<EclisoftOnboardingResultadoDto>> SubirDocumentoOnboardingAsync(string url, string token, string entidad, EclisoftOnboardingClienteDto cliente, byte[] contenido, CancellationToken cancellationToken = default);
}
