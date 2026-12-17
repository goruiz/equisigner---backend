namespace Equisigner.Features.Firmas.Cliente.Infraestructura;

/// <summary>
/// DTO de respuesta del microservicio externo de consulta de clientes, equivalente a
/// Entidades/Microservicio/Cliente.cs del legacy Equisigner. El microservicio responde un
/// sobre con "codigo" a nivel raiz y los datos del cliente anidados bajo "data".
/// </summary>
public class ClienteMicroservicioRespuestaDto
{
    [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? codigo { get; set; }
    public ClienteMicroservicioDatosDto? data { get; set; }
}

/// <summary>
/// Datos del cliente anidados en la respuesta del microservicio (nodo "data"). Algunos campos
/// (ej. codigos de provincia/ciudad) pueden llegar como numero o como string segun el registro,
/// por lo que se usa un converter tolerante, igual que el legacy con JObject/dynamic.
/// </summary>
public class ClienteMicroservicioDatosDto
{
    public string? cli_nombre { get; set; }
    public string? cli_apellido1 { get; set; }
    public string? cli_apellido2 { get; set; }
    public string? cli_dir_detalle { get; set; }

    [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? cli_dir_cod_prov { get; set; }

    [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? cli_dir_cod_ciudad { get; set; }
}
