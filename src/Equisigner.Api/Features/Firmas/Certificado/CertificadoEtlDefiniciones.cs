using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Certificado;

/// <summary>
/// Definiciones ETL (Fase topologica 1: catalogo puro, sin FKs externas) del modulo
/// <c>Certificado</c>. El <c>Id</c> (Guid) destino se calcula de forma deterministica a partir
/// del <c>Id</c> legacy (hash MD5).
/// </summary>
public static class CertificadoEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Certificado_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Nombre,
    Clave,
    Acronimo,
    Archivo,
    Estado AS Activo,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Certificado";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Certificado]",
            nombreSimpleDestino: "Certificado",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Nombre", "Clave", "Acronimo", "Archivo", "Activo", "FechaCreacion", "CreadoPor", "EsEliminado"],
            columnasClavePrimaria: ["Id"])
    ];
}
