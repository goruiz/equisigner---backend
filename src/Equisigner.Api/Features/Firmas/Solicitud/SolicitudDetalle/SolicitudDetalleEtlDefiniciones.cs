using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Solicitud;

/// <summary>
/// Definiciones ETL (Fase topologica 5: entidad hija/transaccional, depende de Solicitud) del
/// modulo <c>SolicitudDetalle</c>. El <c>Id</c> legacy ya es un Guid nativo (almacenado como
/// <c>varchar(300)</c>, validado directamente contra produccion) por lo que se castea sin
/// necesidad de hash. Es transaccional (<c>EsTransaccional = true</c>) por el mismo motivo que
/// <see cref="SolicitudEtlDefiniciones"/>: representa firmantes individuales cuyo estado cambia
/// en ciclos sucesivos del flujo de firma. Ver Docs/09-Modulo-NucleoFirmas.md del repo origen de
/// Equisigner.
/// </summary>
public static class SolicitudDetalleEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(Id AS UNIQUEIDENTIFIER) AS Id,
    CASE WHEN SolicitudId IS NULL THEN NULL ELSE CAST(SolicitudId AS UNIQUEIDENTIFIER) END AS SolicitudId,
    CASE WHEN EstadoId IS NULL THEN NULL ELSE CAST(HASHBYTES('MD5', CONCAT('Estado_', CAST(EstadoId AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) END AS EstadoId,
    Orden,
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
    Usuario,
    CAST(IdDependiente AS UNIQUEIDENTIFIER) AS IdDependiente
FROM dbo.SolicitudDetalle";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 2,
            fase: 5,
            nombreTablaOrigen: "[dbo].[SolicitudDetalle]",
            nombreSimpleDestino: "SolicitudDetalle",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "SolicitudId", "EstadoId", "Orden", "Identificacion", "Celular", "Email", "FechaIngreso", "FechaVigencia", "IngresoGestorDocumental", "DescripcionIngresoGestorDocumental", "SignUuid", "DocId", "UrlFirma", "MotivoRechazo", "SolicitudValida", "EmailNotificantes", "Usuario", "IdDependiente"],
            columnasClavePrimaria: ["Id"],
            esTransaccional: true)
    ];
}
