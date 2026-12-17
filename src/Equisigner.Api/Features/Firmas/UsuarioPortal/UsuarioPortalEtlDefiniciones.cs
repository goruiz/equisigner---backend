using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Definiciones ETL (Fase topologica 1: catalogo sin FKs salientes propias, aunque es
/// referenciada por <c>UsuarioPortalMenu</c>) del modulo <c>UsuarioPortal</c> (tabla legacy
/// "Usuario"). El <c>Id</c> (Guid) destino se calcula de forma deterministica a partir del
/// <c>Id</c> legacy (hash MD5). Ver Docs/07-Modulo-Usuario-Menu.md del repo origen de Equisigner.
/// </summary>
public static class UsuarioPortalEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('UsuarioPortal_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Nombre AS Nombre,
    Email AS Email,
    rol AS Rol,
    Estado AS Activo,
    CAST(Fecha AS DATETIME) AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Usuario";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Usuario]",
            nombreSimpleDestino: "UsuarioPortal",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Nombre", "Email", "Rol", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado"],
            columnasClavePrimaria: ["Id"])
    ];
}
