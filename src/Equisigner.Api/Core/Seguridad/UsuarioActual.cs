using System.Security.Claims;

namespace Equisigner.Core.Seguridad;

/// <summary>
/// Identidad del usuario que ejecuta la petición, usada para los campos de auditoría (<c>CreadoPor</c>, <c>ModificadoPor</c>...).
/// Es el único punto del código que lee claims: al habilitar autenticación sólo hay que ajustar esta clase.
/// </summary>
public interface IUsuarioActual
{
    /// <summary>Id (Guid) del usuario autenticado, o <see cref="Guid.Empty"/> si no hay sesión (p. ej. trabajos en segundo plano o API sin autenticación).</summary>
    Guid ObtenerId();

    /// <summary>Correo electrónico del usuario autenticado, o <c>null</c> si no hay sesión.</summary>
    string? ObtenerEmail();
}

/// <summary>
/// Implementación basada en el <see cref="HttpContext"/> actual. Busca el identificador en los claims
/// <c>id</c>, <c>sub</c> y <see cref="ClaimTypes.NameIdentifier"/> (en ese orden) y el correo en <c>email</c> / <see cref="ClaimTypes.Email"/>.
/// </summary>
public sealed class UsuarioActualHttp(IHttpContextAccessor httpContextAccessor) : IUsuarioActual
{
    private static readonly string[] TiposClaimId = ["id", "sub", ClaimTypes.NameIdentifier];
    private static readonly string[] TiposClaimEmail = ["email", ClaimTypes.Email];

    public Guid ObtenerId()
    {
        foreach (var valor in BuscarClaims(TiposClaimId))
        {
            if (Guid.TryParse(valor, out var id))
                return id;
        }

        return Guid.Empty;
    }

    public string? ObtenerEmail() => BuscarClaims(TiposClaimEmail).FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor));

    private IEnumerable<string?> BuscarClaims(string[] tipos)
    {
        var usuario = httpContextAccessor.HttpContext?.User;
        if (usuario is null)
            yield break;

        foreach (var tipo in tipos)
            yield return usuario.FindFirst(tipo)?.Value;
    }
}
