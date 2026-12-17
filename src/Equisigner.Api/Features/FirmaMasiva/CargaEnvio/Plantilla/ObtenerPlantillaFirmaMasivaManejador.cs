using ClosedXML.Excel;
using Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.Plantilla;

/// <summary>
/// Genera la plantilla Excel para una carga de Firma Masiva.
/// </summary>
public sealed class ObtenerPlantillaFirmaMasivaManejador
{
    private const string TipoContenidoExcel =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Crea la plantilla en memoria.
    /// </summary>
    public (byte[] Contenido, string TipoContenido, string NombreArchivo) EjecutarAsync()
    {
        using var libro = new XLWorkbook();
        var datos = libro.Worksheets.Add("Datos");
        var instrucciones = libro.Worksheets.Add("Instrucciones");
        var encabezados = new[]
        {
            "IDENTIFICACION", "NOMBRES", "CORREO", "CELULAR", "ARCHIVO", "CORREO_COPIA", "CODIGO"
        };

        for (var indice = 0; indice < encabezados.Length; indice++)
        {
            var celda = datos.Cell(1, indice + 1);
            celda.Value = encabezados[indice];
            if (indice < 4)
                celda.Style.Font.Bold = true;
        }

        // IDENTIFICACION y CELULAR como texto para conservar ceros iniciales.
        datos.Column(1).Style.NumberFormat.Format = "@";
        datos.Column(4).Style.NumberFormat.Format = "@";
        datos.Row(1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        datos.Columns(1, encabezados.Length).AdjustToContents();

        instrucciones.Cell(1, 1).Value = "Columna";
        instrucciones.Cell(1, 2).Value = "Obligatoria";
        instrucciones.Cell(1, 3).Value = "Descripción";
        instrucciones.Row(1).Style.Font.Bold = true;
        var textos = new[]
        {
            ("IDENTIFICACION", "Sí", $"Identificación del destinatario; se conserva como texto (máximo {LimitesFirmaMasiva.MaxIdentificacion})."),
            ("NOMBRES", "Sí", "Nombres del destinatario."),
            ("CORREO", "Sí", $"Correo electrónico del destinatario (máximo {LimitesFirmaMasiva.MaxCorreo})."),
            ("CELULAR", "Sí", $"Celular del destinatario (solo dígitos, opcionalmente con + al inicio; máximo {LimitesFirmaMasiva.MaxCelular})."),
            ("ARCHIVO", "No", "Nombre del PDF en la carpeta. Si va vacío, se busca <IDENTIFICACION>.pdf o *-<IDENTIFICACION>.pdf."),
            ("CORREO_COPIA", "No", $"Correo que recibe copia de la notificación (máximo {LimitesFirmaMasiva.MaxCorreo})."),
            ("CODIGO", "No", "Referencia interna libre.")
        };

        for (var indice = 0; indice < textos.Length; indice++)
        {
            var fila = indice + 2;
            instrucciones.Cell(fila, 1).Value = textos[indice].Item1;
            instrucciones.Cell(fila, 2).Value = textos[indice].Item2;
            instrucciones.Cell(fila, 3).Value = textos[indice].Item3;
        }

        instrucciones.Columns(1, 3).AdjustToContents();
        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return (memoria.ToArray(), TipoContenidoExcel, "plantilla-firma-masiva.xlsx");
    }
}
