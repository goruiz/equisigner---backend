using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.CatalogoCredenciales;

/// <summary>
/// Definiciones ETL (Fase topológica 1: catálogo puro, sin FKs externas) del módulo
/// <c>CatalogoCredenciales</c>. El <c>Id</c> (Guid) destino se calcula de forma determinística a
/// partir del <c>Id</c> legacy (hash MD5), igual que en <see cref="Estado.EstadoEtlDefiniciones"/>.
/// NOTA: <c>Token</c>, <c>Token2</c> y <c>Contrasena</c> se replican en texto plano tal cual el
/// legacy, por decisión explícita del equipo (ver Docs/05-Modulo-CatalogoCredenciales.md).
/// </summary>
public static class CatalogoCredencialEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('CatalogoCredenciales_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Url,
    Token,
    Token2,
    Usuario,
    Contrasena,
    Otp,
    Identificador,
    Entorno,
    PlantillaHTML AS PlantillaHtml,
    Estado AS Activo,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.CatalogoCredenciales";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[CatalogoCredenciales]",
            nombreSimpleDestino: "CatalogoCredencial",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Url", "Token", "Token2", "Usuario", "Contrasena", "Otp", "Identificador", "Entorno", "PlantillaHtml", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado"],
            columnasClavePrimaria: ["Id"])
    ];
}
