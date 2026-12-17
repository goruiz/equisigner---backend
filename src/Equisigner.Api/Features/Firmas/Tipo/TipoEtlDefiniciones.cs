using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Tipo;

/// <summary>
/// Definiciones ETL (Fase topologica 1: catalogo puro, sin FKs externas) del modulo <c>Tipo</c>.
/// El <c>Id</c> (Guid) destino se calcula de forma deterministica a partir del <c>Id</c> legacy
/// (hash MD5), igual que en <see cref="Estado.EstadoEtlDefiniciones"/>.
/// </summary>
public static class TipoEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Tipo_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Descipcion AS Descripcion,
    Estado AS Activo,
    CAST(0 AS BIT) AS EsEliminado,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Tipo";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Tipo]",
            nombreSimpleDestino: "Tipo",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Descripcion", "Activo", "EsEliminado", "FechaCreacion", "CreadoPor", "IdLegacy"],
            columnasClavePrimaria: ["Id"])
    ];
}
