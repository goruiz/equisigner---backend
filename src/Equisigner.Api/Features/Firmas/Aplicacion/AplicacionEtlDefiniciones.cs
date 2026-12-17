using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Aplicacion;

/// <summary>
/// Definiciones ETL (Fase topológica 1: catálogo puro, sin FKs externas) del módulo <c>Aplicacion</c>.
/// El <c>Id</c> (Guid) destino se calcula de forma determinística a partir del <c>Id</c> legacy
/// (hash MD5), igual que en <see cref="Estado.EstadoEtlDefiniciones"/>, evitando una segunda
/// consulta de correlación. Ver Docs/02-Modulo-Aplicacion.md del repo origen de Equisigner.
/// </summary>
public static class AplicacionEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Aplicacion_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Descipcion AS Descripcion,
    UrlRedireccion,
    Metodos,
    Estado AS Activo,
    CAST(Fecha AS DATETIME) AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Aplicacion";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Aplicacion]",
            nombreSimpleDestino: "Aplicacion",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Descripcion", "UrlRedireccion", "Metodos", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado", "IdLegacy"],
            columnasClavePrimaria: ["Id"])
    ];
}
