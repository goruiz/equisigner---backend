using FluentValidation;

namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;

public sealed class ObtenerLotesFirmaMasivaPaginadoValidador : AbstractValidator<ObtenerLotesFirmaMasivaPaginadoSolicitudDto>
{
    public const int MaxTamanoPagina = 100;

    public ObtenerLotesFirmaMasivaPaginadoValidador()
    {
        RuleFor(x => x.Estado)
            .Must(estado => TryParseEstado(estado, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Estado))
            .WithMessage(
                $"El estado no es válido. Valores permitidos: {string.Join(", ", Enum.GetNames<EstadoLoteFirmaMasiva>())}");

        RuleFor(x => x)
            .Must(x => x.FechaDesde!.Value.Date <= x.FechaHasta!.Value.Date)
            .When(x => x.FechaDesde.HasValue && x.FechaHasta.HasValue)
            .WithMessage("La fecha desde no puede ser mayor que la fecha hasta");

        RuleFor(x => x.Texto)
            .Must(texto => texto!.Trim().Length <= 100)
            .When(x => !string.IsNullOrWhiteSpace(x.Texto))
            .WithMessage("El texto de búsqueda no puede superar 100 caracteres");

        RuleFor(x => x.PageSize)
            .LessThanOrEqualTo(MaxTamanoPagina)
            .WithMessage($"El tamaño de página no puede superar {MaxTamanoPagina}");
    }

    /// <summary>
    /// Acepta solo nombres del enum (sin distinguir mayúsculas), no valores numéricos.
    /// </summary>
    public static bool TryParseEstado(string? valor, out EstadoLoteFirmaMasiva estado)
    {
        estado = default;
        var texto = valor?.Trim();
        return !string.IsNullOrEmpty(texto)
            && !int.TryParse(texto, out _)
            && Enum.TryParse(texto, ignoreCase: true, out estado)
            && Enum.IsDefined(estado);
    }
}
