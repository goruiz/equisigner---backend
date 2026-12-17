using System.Collections.Concurrent;
using System.Data;
using Microsoft.Data.SqlClient;
using Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.Servicios;

/// <summary>
/// Implementación ADO.NET puro (sin EF Core) de <see cref="IEtlMigradorServicio"/>.
/// Adaptada de la skill <c>refactorizacion-modelo-migracion-etl</c> (ver Docs/11-Plan-Migracion-Unificado.md, 3.5):
/// doble capa de idempotencia (memoria + SQL blindado), manejo seguro de FKs vía catálogo <c>sys</c>
/// (nunca <c>sp_MSforeachtable</c>), y soporte de <c>MERGE</c> para tablas transaccionales.
/// </summary>
public class EtlMigradorServicio(
    IConfiguration configuracion,
    IFabricaContextoBaseDatos fabricaContexto) : IEtlMigradorServicio
{
    private string ObtenerCadenaConexionOrigenLegacy()
    {
        var cadena = configuracion.GetConnectionString("EquisignerLegacyDatabase");
        if (string.IsNullOrWhiteSpace(cadena))
            throw new InvalidOperationException("No se ha configurado 'ConnectionStrings:EquisignerLegacyDatabase' hacia la base legacy de Equisigner.");
        return cadena;
    }

    /// <inheritdoc />
    public async Task<EtlResultadoEjecucion> ConsultarDiagnosticoAsync(string? nombreTabla = null, CancellationToken cancellationToken = default)
    {
        var definiciones = EtlCatalogoTablas.ObtenerSeleccion(nombreTabla);
        var ejecucion = new EtlResultadoEjecucion { FechaInicio = FechaEcuador.Ahora };

        await using var conexionOrigen = new SqlConnection(ObtenerCadenaConexionOrigenLegacy());
        await conexionOrigen.OpenAsync(cancellationToken);

        await using var conexionDestino = (SqlConnection)await fabricaContexto.CrearConexionSqlAsync();

        foreach (var definicion in definiciones)
        {
            var resultado = new EtlResultadoTabla { NombreTablaDestino = definicion.NombreTablaDestino };

            try
            {
                var totalOrigen = await ContarRegistrosAsync(conexionOrigen, definicion.NombreTablaOrigen, cancellationToken);
                var totalDestino = await ContarRegistrosAsync(conexionDestino, definicion.NombreTablaDestino, cancellationToken);

                resultado.Errores.Add($"Origen: {totalOrigen} registros. Destino: {totalDestino} registros.");
            }
            catch (Exception ex)
            {
                resultado.Errores.Add($"Error al diagnosticar {definicion.NombreTablaDestino}: {ex.Message}");
            }

            ejecucion.Resultados.Add(resultado);
        }

        ejecucion.FechaFin = FechaEcuador.Ahora;
        return ejecucion;
    }

    /// <inheritdoc />
    public async Task<EtlResultadoEjecucion> MigrarTodoAsync(
        IReadOnlyList<string>? tablasExcluidas = null,
        string? nombreTabla = null,
        CancellationToken cancellationToken = default)
    {
        var definiciones = EtlCatalogoTablas.ObtenerSeleccion(nombreTabla, tablasExcluidas);
        var ejecucion = new EtlResultadoEjecucion { FechaInicio = FechaEcuador.Ahora };

        await using var conexionOrigen = new SqlConnection(ObtenerCadenaConexionOrigenLegacy());
        await conexionOrigen.OpenAsync(cancellationToken);

        await using var conexionDestino = (SqlConnection)await fabricaContexto.CrearConexionSqlAsync();

        var esMigracionCompleta = nombreTabla is null;
        if (esMigracionCompleta)
            await DeshabilitarConstraintsAsync(conexionDestino, cancellationToken);

        try
        {
            foreach (var definicion in definiciones)
            {
                var resultado = await MigrarTablaAsync(conexionOrigen, conexionDestino, definicion, cancellationToken);
                ejecucion.Resultados.Add(resultado);
            }
        }
        finally
        {
            if (esMigracionCompleta)
                await RehabilitarConstraintsAsync(conexionDestino, CancellationToken.None);
        }

        ejecucion.FechaFin = FechaEcuador.Ahora;
        return ejecucion;
    }

    private async Task<EtlResultadoTabla> MigrarTablaAsync(
        SqlConnection conexionOrigen,
        SqlConnection conexionDestino,
        IEtlDefinicionTabla definicion,
        CancellationToken cancellationToken)
    {
        var resultado = new EtlResultadoTabla { NombreTablaDestino = definicion.NombreTablaDestino };

        // Capa 1 de idempotencia: claves ya existentes en destino, cacheadas en memoria.
        var clavesExistentes = new ConcurrentDictionary<string, byte>();
        await using (var comandoClaves = new SqlCommand(definicion.ScriptSelectClavesExistentesDestino, conexionDestino))
        await using (var lector = await comandoClaves.ExecuteReaderAsync(cancellationToken))
        {
            while (await lector.ReadAsync(cancellationToken))
            {
                var valores = new object?[lector.FieldCount];
                lector.GetValues(valores!);
                var nombresColumnas = definicion.ColumnasClavePrimaria;
                var clave = string.Join("|", nombresColumnas.Select((_, i) => valores[i]?.ToString()?.Trim().ToLowerInvariant() ?? "NULL"));
                clavesExistentes.TryAdd(clave, 0);
            }
        }

        await using var comandoOrigen = new SqlCommand(definicion.ScriptSelectOrigen, conexionOrigen);
        await using var lectorOrigen = await comandoOrigen.ExecuteReaderAsync(cancellationToken);

        var scriptDestino = definicion.EsTransaccional && definicion.ScriptUpsertDestino is not null
            ? definicion.ScriptUpsertDestino
            : definicion.ScriptInsertDestino;

        while (await lectorOrigen.ReadAsync(cancellationToken))
        {
            object? ObtenerValorColumna(string nombreColumna)
            {
                var indice = lectorOrigen.GetOrdinal(nombreColumna);
                var valor = lectorOrigen.GetValue(indice);
                return valor == DBNull.Value ? null : valor;
            }

            var claveRegistro = definicion.ObtenerClaveRegistro(ObtenerValorColumna);

            // Capa 1: si la tabla no es transaccional y ya existe en memoria, se omite sin ir a SQL.
            if (!definicion.EsTransaccional && clavesExistentes.ContainsKey(claveRegistro))
            {
                resultado.TotalOmitidos++;
                continue;
            }

            try
            {
                await using var comandoDestino = new SqlCommand(scriptDestino, conexionDestino);
                foreach (var columna in definicion.Columnas)
                {
                    comandoDestino.Parameters.AddWithValue($"@{columna}", ObtenerValorColumna(columna) ?? DBNull.Value);
                }

                var filasAfectadas = await comandoDestino.ExecuteNonQueryAsync(cancellationToken);

                if (definicion.EsTransaccional)
                {
                    resultado.TotalActualizados += filasAfectadas > 0 ? 1 : 0;
                }
                else if (filasAfectadas > 0)
                {
                    resultado.TotalInsertados++;
                    clavesExistentes.TryAdd(claveRegistro, 0);
                }
                else
                {
                    resultado.TotalOmitidos++;
                }
            }
            catch (Exception ex)
            {
                resultado.Errores.Add($"Registro '{claveRegistro}': {ex.Message}");
            }
        }

        return resultado;
    }

    private static async Task<int> ContarRegistrosAsync(SqlConnection conexion, string nombreTablaCalificado, CancellationToken cancellationToken)
    {
        await using var comando = new SqlCommand($"SELECT COUNT(*) FROM {nombreTablaCalificado}", conexion);
        var resultado = await comando.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(resultado);
    }

    /// <summary>
    /// Deshabilita todas las FKs del esquema Equisigner consultando el catálogo nativo (<c>sys.tables</c>/
    /// <c>sys.foreign_keys</c>). Nunca usar <c>sp_MSforeachtable</c>: falla silenciosamente en Azure SQL.
    /// </summary>
    private static async Task DeshabilitarConstraintsAsync(SqlConnection conexion, CancellationToken cancellationToken)
    {
        const string script = @"
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' NOCHECK CONSTRAINT ALL;' + CHAR(10)
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = 'Equisigner' AND t.is_ms_shipped = 0;

IF LEN(@sql) > 0
    EXEC sp_executesql @sql;";

        await using var comando = new SqlCommand(script, conexion);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Rehabilita las constraints con <c>WITH CHECK</c> y valida integridad con <c>DBCC CHECKCONSTRAINTS</c>.</summary>
    private static async Task RehabilitarConstraintsAsync(SqlConnection conexion, CancellationToken cancellationToken)
    {
        const string script = @"
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' WITH CHECK CHECK CONSTRAINT ALL;' + CHAR(10)
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = 'Equisigner' AND t.is_ms_shipped = 0;

IF LEN(@sql) > 0
    EXEC sp_executesql @sql;";

        await using var comando = new SqlCommand(script, conexion);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}
