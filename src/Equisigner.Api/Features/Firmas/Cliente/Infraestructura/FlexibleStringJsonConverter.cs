using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Cliente.Infraestructura;

/// <summary>
/// Converter tolerante para campos del microservicio externo de clientes que a veces responden
/// como string y otras veces como numero (ej. cli_dir_cod_prov, cli_dir_cod_ciudad), replicando
/// el comportamiento dinamico (JObject/dynamic) que el legacy aplicaba con Newtonsoft.Json.
/// </summary>
public class FlexibleStringJsonConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.TryGetInt64(out var valorEntero) ? valorEntero.ToString() : reader.GetDouble().ToString(),
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            JsonTokenType.Null => null,
            _ => null
        };
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteStringValue(value);
    }
}
