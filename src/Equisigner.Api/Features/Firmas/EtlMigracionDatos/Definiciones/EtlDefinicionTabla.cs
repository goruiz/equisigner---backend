using System.Text;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

/// <summary>
/// Implementacion concreta de <see cref="IEtlDefinicionTabla"/>: describe una tabla del catalogo
/// de migracion ETL Equisigner y genera de forma dinamica los scripts SQL de insert/upsert
/// idempotentes a partir de las columnas y clave primaria declaradas.
/// </summary>
public class EtlDefinicionTabla : IEtlDefinicionTabla
{
    public EtlDefinicionTabla(
        int numeroPaso,
        int fase,
        string nombreTablaOrigen,
        string nombreSimpleDestino,
        string scriptSelectOrigen,
        IReadOnlyList<string> columnas,
        IReadOnlyList<string> columnasClavePrimaria,
        bool esTransaccional = false,
        string esquemaDestino = "Equisigner")
    {
        NumeroPaso = numeroPaso;
        Fase = fase;
        NombreTablaOrigen = nombreTablaOrigen;
        NombreSimpleDestino = nombreSimpleDestino;
        EsquemaDestino = esquemaDestino;
        ScriptSelectOrigen = scriptSelectOrigen;
        Columnas = columnas;
        ColumnasClavePrimaria = columnasClavePrimaria;
        EsTransaccional = esTransaccional;
    }

    public int NumeroPaso { get; }

    public int Fase { get; }

    public string NombreTablaOrigen { get; }

    public string NombreSimpleDestino { get; }

    public string EsquemaDestino { get; }

    public string NombreTablaDestino => $"[{EsquemaDestino}].[{NombreSimpleDestino}]";

    public string ScriptSelectOrigen { get; }

    public IReadOnlyList<string> Columnas { get; }

    public IReadOnlyList<string> ColumnasClavePrimaria { get; }

    public bool EsTransaccional { get; }

    public string ScriptSelectClavesExistentesDestino =>
        $"SELECT {string.Join(", ", ColumnasClavePrimaria)} FROM {NombreTablaDestino}";

    public string ScriptInsertDestino
    {
        get
        {
            var listaColumnas = string.Join(", ", Columnas.Select(c => $"[{c}]"));
            var listaParametros = string.Join(", ", Columnas.Select(c => $"@{c}"));
            var condicionClave = string.Join(" AND ", ColumnasClavePrimaria.Select(c => $"[{c}] = @{c}"));

            return $"""
                IF NOT EXISTS (SELECT 1 FROM {NombreTablaDestino} WHERE {condicionClave})
                INSERT INTO {NombreTablaDestino} ({listaColumnas})
                VALUES ({listaParametros});
                """;
        }
    }

    public string? ScriptUpsertDestino
    {
        get
        {
            if (!EsTransaccional)
                return null;

            var columnasNoClave = Columnas.Where(c => !ColumnasClavePrimaria.Contains(c)).ToList();
            var condicionClave = string.Join(" AND ", ColumnasClavePrimaria.Select(c => $"destino.[{c}] = origen.[{c}]"));
            var listaColumnas = string.Join(", ", Columnas.Select(c => $"[{c}]"));
            var listaValores = string.Join(", ", Columnas.Select(c => $"origen.[{c}]"));
            var listaActualizacion = string.Join(", ", columnasNoClave.Select(c => $"destino.[{c}] = origen.[{c}]"));

            var origenSelect = string.Join(", ", Columnas.Select(c => $"@{c} AS [{c}]"));

            var sb = new StringBuilder();
            sb.AppendLine($"MERGE {NombreTablaDestino} AS destino");
            sb.AppendLine($"USING (SELECT {origenSelect}) AS origen");
            sb.AppendLine($"ON {condicionClave}");
            if (columnasNoClave.Count > 0)
            {
                sb.AppendLine("WHEN MATCHED THEN");
                sb.AppendLine($"    UPDATE SET {listaActualizacion}");
            }
            sb.AppendLine("WHEN NOT MATCHED THEN");
            sb.AppendLine($"    INSERT ({listaColumnas}) VALUES ({listaValores});");

            return sb.ToString();
        }
    }

    public string ObtenerClaveRegistro(Func<string, object?> obtenerValorColumna) =>
        string.Join("|", ColumnasClavePrimaria.Select(c => obtenerValorColumna(c)?.ToString()?.Trim().ToLowerInvariant() ?? "NULL"));
}
