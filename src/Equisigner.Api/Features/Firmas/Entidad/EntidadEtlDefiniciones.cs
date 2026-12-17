using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Entidad;

/// <summary>
/// Definiciones ETL (Fase topologica 3: depende de <c>Aplicacion</c>) del modulo <c>Entidad</c>
/// (tabla legacy "Entidad"). El <c>Id</c> (Guid) destino se calcula de forma deterministica a
/// partir del <c>Id</c> legacy (hash MD5).
/// </summary>
public static class EntidadEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Entidad_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    CAST(HASHBYTES('MD5', CONCAT('Aplicacion_', CAST(AplicacionId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS AplicacionId,
    Descipcion AS Descripcion,
    Clase,
    SubClase,
    MesesVigencia,
    Otp,
    PosicionFirma,
    SubirGestorDocumental,
    TipoDocumento,
    TipoDocumentoEnvio,
    TextoContenido,
    TextoAceptacion,
    TextoRechazo,
    TextoExpirado,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Entidad";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 3,
            nombreTablaOrigen: "[dbo].[Entidad]",
            nombreSimpleDestino: "Entidad",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "AplicacionId", "Descripcion", "Clase", "SubClase", "MesesVigencia", "Otp", "PosicionFirma", "SubirGestorDocumental", "TipoDocumento", "TipoDocumentoEnvio", "TextoContenido", "TextoAceptacion", "TextoRechazo", "TextoExpirado", "FechaCreacion", "CreadoPor", "EsEliminado", "IdLegacy"],
            columnasClavePrimaria: ["Id"])
    ];
}
