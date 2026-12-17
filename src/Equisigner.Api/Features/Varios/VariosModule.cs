using Equisigner.Features.Varios.HtmlToPdf;

namespace Equisigner.Features.Varios;

/// <summary>Utilidades transversales del producto (<c>/api/varios/...</c>).</summary>
public static class VariosModule
{
    /// <summary>Mapea los endpoints de utilidades bajo <c>/api/varios</c>.</summary>
    public static IEndpointRouteBuilder MapVarios(this RouteGroupBuilder api)
    {
        var grupo = api.MapGroup("/varios").WithTags("Varios");
        grupo.MapHtmlToPdfPuntoEntrada();
        return api;
    }
}
