using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Solicitud;

/// <summary>
/// Definiciones ETL (Fase topologica 4: entidad transaccional, depende de Estado/Entidad/Tipo)
/// del modulo <c>Solicitud</c>. El <c>Id</c> legacy ya es un Guid nativo (almacenado como
/// varchar(300)) por lo que se castea sin necesidad de hash. Es transaccional
/// (<c>EsTransaccional = true</c>) porque el estado de una solicitud cambia en ciclos sucesivos
/// del flujo de firma (generada, firmada, rechazada, anulada, reprocesada).
/// </summary>
public static class SolicitudEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(Id AS UNIQUEIDENTIFIER) AS Id,
    CASE WHEN EstadoId IS NULL THEN NULL ELSE CAST(HASHBYTES('MD5', CONCAT('Estado_', CAST(EstadoId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) END AS EstadoId,
    CAST(HASHBYTES('MD5', CONCAT('Entidad_', CAST(EntidadId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS EntidadId,
    CASE WHEN SubEntidadId IS NULL THEN NULL ELSE CAST(HASHBYTES('MD5', CONCAT('Entidad_', CAST(SubEntidadId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) END AS SubEntidadId,
    CASE WHEN TipoId IS NULL THEN NULL ELSE CAST(HASHBYTES('MD5', CONCAT('Tipo_', CAST(TipoId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) END AS TipoId,
    Usuario,
    CAST(IdDependiente AS UNIQUEIDENTIFIER) AS IdDependiente,
    Codigo,
    Identificacion,
    Celular,
    Email,
    FechaIngreso,
    FechaVigencia,
    IngresoGestorDocumental,
    DescripcionIngresoGestorDocumental,
    SignUuid,
    DocId,
    UrlFirma,
    MotivoRechazo,
    SolicitudValida,
    EmailNotificantes,
    Pagina,
    FirmarP12,
    FirmanteFirmarP12
FROM dbo.Solicitud";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 4,
            nombreTablaOrigen: "[dbo].[Solicitud]",
            nombreSimpleDestino: "Solicitud",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "EstadoId", "EntidadId", "SubEntidadId", "TipoId", "Usuario", "IdDependiente", "Codigo", "Identificacion", "Celular", "Email", "FechaIngreso", "FechaVigencia", "IngresoGestorDocumental", "DescripcionIngresoGestorDocumental", "SignUuid", "DocId", "UrlFirma", "MotivoRechazo", "SolicitudValida", "EmailNotificantes", "Pagina", "FirmarP12", "FirmanteFirmarP12"],
            columnasClavePrimaria: ["Id"],
            esTransaccional: true)
    ];
}
