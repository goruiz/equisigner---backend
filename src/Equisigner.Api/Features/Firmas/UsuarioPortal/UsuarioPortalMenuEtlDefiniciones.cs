using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Definiciones ETL (Fase topologica 3: relacion/tabla puente, depende de <c>UsuarioPortal</c>
/// y <c>Menu</c>) del modulo <c>UsuarioPortalMenu</c> (tabla legacy "UsuarioMenu"). Los Ids
/// (Guid) destino se calculan de forma deterministica a partir de los Ids legacy (hash MD5) de
/// cada tabla relacionada, evitando joins de correlacion adicionales. Ver
/// Docs/07-Modulo-Usuario-Menu.md del repo origen de Equisigner.
/// </summary>
public static class UsuarioPortalMenuEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('UsuarioPortalMenu_', CAST(um.Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    CAST(HASHBYTES('MD5', CONCAT('UsuarioPortal_', CAST(um.UsuarioId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS UsuarioPortalId,
    CAST(HASHBYTES('MD5', CONCAT('Menu_', CAST(um.MenuId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS MenuId,
    um.Estado AS Activo,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    um.Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.UsuarioMenu um";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 3,
            nombreTablaOrigen: "[dbo].[UsuarioMenu]",
            nombreSimpleDestino: "UsuarioPortalMenu",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "UsuarioPortalId", "MenuId", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado"],
            columnasClavePrimaria: ["Id"])
    ];
}
