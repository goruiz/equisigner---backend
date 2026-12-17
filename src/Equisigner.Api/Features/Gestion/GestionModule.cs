using Equisigner.Features.Gestion.Fachada;

namespace Equisigner.Features.Gestion;

/// <summary>
/// Registro del módulo Gestión (grupos, usuarios con permiso de visualización y fachada <c>/Gestion/*</c>). Los manejadores y
/// validadores se registran por convención en <c>AddServiciosApi</c> / <c>AddInfraestructura</c>; este módulo no necesita servicios propios.
/// </summary>
public static class GestionModule
{
    /// <summary>Registra los servicios del módulo (los manejadores y validadores se registran por convención).</summary>
    public static IServiceCollection AddGestion(this IServiceCollection services, IConfiguration configuracion) => services;

    /// <summary>
    /// Mapea la fachada de compatibilidad bajo <c>/Gestion</c> (fuera del grupo <c>/api</c>, porque el frontend la consume sin ese prefijo).
    /// </summary>
    public static IEndpointRouteBuilder MapGestion(this IEndpointRouteBuilder app) => app.MapGestionFachada();
}
