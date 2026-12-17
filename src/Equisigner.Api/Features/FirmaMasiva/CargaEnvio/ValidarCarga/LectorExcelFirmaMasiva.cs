using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Lee y normaliza la primera hoja de un Excel de Firma Masiva.
/// </summary>
public sealed class LectorExcelFirmaMasiva
{
    private static readonly string[] ColumnasObligatorias = ["IDENTIFICACION", "NOMBRES", "CORREO", "CELULAR"];

    public IReadOnlyList<FilaExcelCarga> Leer(Stream archivo, int maxFilas)
    {
        using var libro = new XLWorkbook(archivo);
        var hoja = libro.Worksheets.FirstOrDefault()
            ?? throw new ValidacionAppException("El Excel no contiene hojas");
        var encabezados = ObtenerEncabezados(hoja);
        var faltantes = ColumnasObligatorias.Where(columna => !encabezados.ContainsKey(columna)).ToList();
        if (faltantes.Count > 0)
        {
            throw new ValidacionAppException(
                $"Faltan las columnas obligatorias: {string.Join(", ", faltantes)}");
        }

        var filas = new List<FilaExcelCarga>();
        var ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 1;
        for (var numeroFila = 2; numeroFila <= ultimaFila; numeroFila++)
        {
            var fila = hoja.Row(numeroFila);
            var valores = encabezados.ToDictionary(
                par => par.Key,
                par => ObtenerTexto(fila.Cell(par.Value)));
            if (valores.Values.All(string.IsNullOrWhiteSpace))
                continue;

            filas.Add(new FilaExcelCarga
            {
                NumeroFila = numeroFila,
                Identificacion = valores["IDENTIFICACION"],
                Nombres = valores["NOMBRES"],
                Correo = valores["CORREO"],
                Celular = valores["CELULAR"],
                Archivo = valores.GetValueOrDefault("ARCHIVO"),
                CorreoCopia = valores.GetValueOrDefault("CORREO_COPIA"),
                Codigo = valores.GetValueOrDefault("CODIGO")
            });
        }

        if (filas.Count > maxFilas)
            throw new ValidacionAppException($"El Excel supera el máximo de {maxFilas} filas con datos");

        return filas;
    }

    private static Dictionary<string, int> ObtenerEncabezados(IXLWorksheet hoja)
    {
        var encabezados = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var ultimaColumna = hoja.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
        for (var columna = 1; columna <= ultimaColumna; columna++)
        {
            var nombre = Normalizar(ObtenerTexto(hoja.Cell(1, columna)));
            if (!string.IsNullOrEmpty(nombre) && !encabezados.ContainsKey(nombre))
                encabezados[nombre] = columna;
        }

        return encabezados;
    }

    private static string ObtenerTexto(IXLCell celda)
    {
        if (celda.DataType == XLDataType.Number)
            return celda.GetFormattedString().Trim();

        return celda.GetString().Trim();
    }

    private static string Normalizar(string valor)
    {
        var texto = valor.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
        return new string(texto
            .Where(caracter => CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            .ToArray())
            .Normalize(NormalizationForm.FormC);
    }
}
