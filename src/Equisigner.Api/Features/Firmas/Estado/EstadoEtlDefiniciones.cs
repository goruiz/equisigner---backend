using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Estado;

/// <summary>
/// Definiciones ETL (Fase topológica 1: catálogo puro, sin FKs externas) del módulo <c>Estado</c>.
/// El <c>Id</c> (Guid) destino se calcula de forma determinística a partir del <c>Id</c> legacy
/// (hash MD5), evitando una segunda consulta de correlación para mantener idempotencia entre
/// ejecuciones sucesivas del ETL. El <c>IdLegacy</c> se persiste directamente en la tabla
/// principal <c>Estado</c> (columna <see cref="EstadoEntidad.IdLegacy"/>), por lo que ya no se
/// requiere una tabla satélite de correlación. Ver Docs/01-Modulo-Estado.md del repo origen de Equisigner.
/// </summary>
public static class EstadoEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Estado_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Descipcion AS Descripcion,
    Estado AS Activo,
    CAST(Fecha AS DATETIME) AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Estado";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Estado]",
            nombreSimpleDestino: "Estado",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Descripcion", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado", "IdLegacy"],
            columnasClavePrimaria: ["Id"])
    ];
}
