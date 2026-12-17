using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Definiciones ETL (Fase topologica 1: catalogo puro, sin FKs externas) del modulo <c>Menu</c>
/// (tabla legacy "Menu", Id int). El <c>Id</c> (Guid) destino se calcula de forma deterministica
/// a partir del <c>Id</c> legacy (hash MD5). Ver Docs/07-Modulo-Usuario-Menu.md del repo origen
/// de Equisigner.
/// </summary>
public static class MenuEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Menu_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Acronimo AS Acronimo,
    Descipcion AS Descripcion,
    Icono AS Icono,
    Ruta AS Ruta,
    Orden AS Orden,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Menu";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Menu]",
            nombreSimpleDestino: "Menu",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Acronimo", "Descripcion", "Icono", "Ruta", "Orden", "FechaCreacion", "CreadoPor", "EsEliminado", "IdLegacy"],
            columnasClavePrimaria: ["Id"])
    ];
}
