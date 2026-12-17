using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>
/// Resultado generico de una operacion contra ECLISOFT, equivalente al patron
/// IRespuesta&lt;T&gt; usado en cada metodo del legacy Modelos/Firma.cs.
/// </summary>
public class EclisoftResultadoDto<T>
{
    public bool Exitoso { get; set; }
    public T? Datos { get; set; }
    public string? Mensaje { get; set; }
}

/// <summary>Datos devueltos por la autenticacion ECLISOFT (equivalente a Autenticacion.AResultado).</summary>
public class EclisoftAutenticacionDto
{
    [JsonPropertyName("id_token")]
    public string? IdToken { get; set; }

    [JsonPropertyName("otp")]
    public string? Otp { get; set; }
}

/// <summary>Datos del cliente enviados a ECLISOFT al crear la solicitud (equivalente a Entidades.Microservicio.Cliente.Resultado).</summary>
public class EclisoftClienteDto
{
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public string? Celular { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
}

/// <summary>Posicion de firma de un documento (equivalente a FirmarDocumento.FDocumentos).</summary>
public class EclisoftDocumentoFirmaDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("position")]
    public string Posicion { get; set; } = "10, 10, 150, 59";

    [JsonPropertyName("page")]
    public string Pagina { get; set; } = "0";
}

/// <summary>
/// Datos del cliente enviados a ECLISOFT Onboarding al subir el documento de firma certificada
/// (equivalente a Entidades.Microservicio.Cliente.Resultado, consumido por
/// SolicitudREST.PostFormDataFileOnboarding del legacy).
/// </summary>
public class EclisoftOnboardingClienteDto
{
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public string? Celular { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
}

/// <summary>
/// Resultado de la creacion de la solicitud de firma certificada en ECLISOFT Onboarding
/// (equivalente a Entidades.Firma.SolicitarInformacion.SIResultado del legacy).
/// </summary>
public class EclisoftOnboardingResultadoDto
{
    public bool Resultado { get; set; }
    public string? Detalle { get; set; }
    public string? RequestId { get; set; }
    public string? Url { get; set; }
    public List<EclisoftOnboardingDocumentoDto>? Documentos { get; set; }
}

/// <summary>Documento devuelto por ECLISOFT Onboarding tras la subida (equivalente a SolicitarInformacion.documents).</summary>
public class EclisoftOnboardingDocumentoDto
{
    public int Id { get; set; }
    public string? DocumentName { get; set; }
}
