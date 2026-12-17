using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Solicitud.Documento;

/// <summary>
/// Definiciones ETL (Fase topologica 5: depende de Solicitud/SolicitudDetalle) del modulo
/// <c>Documento</c>. El <c>Id</c> legacy es numerico (long identity) por lo que se calcula un
/// Id destino deterministico via hash MD5. No es transaccional: un documento nunca cambia una
/// vez migrado (solo se agregan nuevos).
/// </summary>
public static class DocumentoEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Documento_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    CASE WHEN SolicitudId IS NULL THEN NULL ELSE CAST(SolicitudId AS UNIQUEIDENTIFIER) END AS SolicitudId,
    CASE WHEN SolicitudDetalleId IS NULL THEN NULL ELSE CAST(SolicitudDetalleId AS UNIQUEIDENTIFIER) END AS SolicitudDetalleId,
    Nombre,
    Extension,
    Tipo,
    Base64,
    Estado AS Activo,
    CAST(Fecha AS DATETIME) AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Documento";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 5,
            nombreTablaOrigen: "[dbo].[Documento]",
            nombreSimpleDestino: "Documento",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "SolicitudId", "SolicitudDetalleId", "Nombre", "Extension", "Tipo", "Base64", "Activo", "FechaCreacion", "CreadoPor"],
            columnasClavePrimaria: ["Id"])
    ];
}
