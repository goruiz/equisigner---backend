using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

namespace Equisigner.Features.Firmas.Cliente;

/// <summary>
/// Definiciones ETL (Fase topologica 1: catalogo puro, sin FKs externas en la BD; la
/// dependencia con CatalogoCredenciales es unicamente de negocio en tiempo de ejecucion, no de
/// datos ETL) del modulo Cliente. El Id (Guid) destino se calcula de forma deterministica a
/// partir del Id legacy (hash MD5), igual que en Estado.EstadoEtlDefiniciones.
/// </summary>
public static class ClienteEtlDefiniciones
{
    private const string ScriptSelectOrigenBase = @"
SELECT
    CAST(HASHBYTES('MD5', CONCAT('Cliente_', CAST(Id AS VARCHAR(20)))) AS UNIQUEIDENTIFIER) AS Id,
    Identificacion,
    Nombres,
    ApellidoPaterno,
    ApellidoMaterno,
    Provincia,
    Ciudad,
    Direccion,
    GETDATE() AS FechaCreacion,
    CAST('00000000-0000-0000-0000-000000000001' AS UNIQUEIDENTIFIER) AS CreadoPor,
    CAST(0 AS BIT) AS EsEliminado,
    Id AS IdLegacy,
    GETDATE() AS FechaSincronizacion
FROM dbo.Cliente";

    public static IReadOnlyList<IEtlDefinicionTabla> Definiciones { get; } =
    [
        new EtlDefinicionTabla(
            numeroPaso: 1,
            fase: 1,
            nombreTablaOrigen: "[dbo].[Cliente]",
            nombreSimpleDestino: "Cliente",
            scriptSelectOrigen: ScriptSelectOrigenBase,
            columnas: ["Id", "Identificacion", "Nombres", "ApellidoPaterno", "ApellidoMaterno", "Provincia", "Ciudad", "Direccion", "FechaCreacion", "CreadoPor", "EsEliminado"],
            columnasClavePrimaria: ["Id"])
    ];
}
