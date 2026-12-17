using System.Text.RegularExpressions;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Valida filas normalizadas y las cruza con los PDFs de entrada, sin acceder al sistema de archivos.
/// </summary>
public sealed class ValidadorCruceFirmaMasiva
{
    // MailAddress acepta dominios sin extensión (juan@gmail); aquí se exige usuario@dominio.ext, sin puntos al inicio, al final ni seguidos.
    private static readonly Regex FormatoCorreo = new(
        @"^[a-zA-Z0-9_%+'-]+(\.[a-zA-Z0-9_%+'-]+)*@([a-zA-Z0-9]([a-zA-Z0-9-]*[a-zA-Z0-9])?\.)+[a-zA-Z]{2,}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public ResultadoCruceFirmaMasiva Validar(
        IReadOnlyList<FilaExcelCarga> filas,
        IReadOnlyList<ArchivoPdfEntrada> archivosPdf)
    {
        var tamanosPdf = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var archivoEntrada in archivosPdf.Where(archivo =>
            string.Equals(Path.GetExtension(archivo.Nombre), ".pdf", StringComparison.OrdinalIgnoreCase)))
        {
            tamanosPdf.TryAdd(archivoEntrada.Nombre, archivoEntrada.Tamano);
        }

        var pdfs = tamanosPdf.Keys.ToList();
        var identificaciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pdfsUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var resultados = new List<FilaCargaRespuestaDto>(filas.Count);

        foreach (var fila in filas)
        {
            var observaciones = new List<string>();
            var identificacion = fila.Identificacion.Trim();
            var nombres = fila.Nombres.Trim();
            var correo = fila.Correo.Trim();
            var celular = NormalizarCelular(fila.Celular);
            var correoCopia = fila.CorreoCopia?.Trim();
            var codigo = fila.Codigo?.Trim();
            var datosInvalidos = false;

            if (string.IsNullOrWhiteSpace(identificacion))
            {
                observaciones.Add("IDENTIFICACION es obligatoria");
                datosInvalidos = true;
            }
            else if (identificacion.Length > LimitesFirmaMasiva.MaxIdentificacion)
            {
                observaciones.Add($"IDENTIFICACION supera {LimitesFirmaMasiva.MaxIdentificacion} caracteres");
                datosInvalidos = true;
            }
            if (string.IsNullOrWhiteSpace(nombres))
            {
                observaciones.Add("NOMBRES es obligatorio");
                datosInvalidos = true;
            }
            if (!EsCorreoValido(correo))
            {
                observaciones.Add("CORREO no tiene un formato válido");
                datosInvalidos = true;
            }
            if (correo.Length > LimitesFirmaMasiva.MaxCorreo)
            {
                observaciones.Add($"CORREO supera {LimitesFirmaMasiva.MaxCorreo} caracteres");
                datosInvalidos = true;
            }
            if (string.IsNullOrEmpty(celular))
            {
                observaciones.Add("CELULAR es obligatorio");
                datosInvalidos = true;
            }
            else
            {
                if (!EsCelularValido(celular))
                {
                    observaciones.Add("CELULAR no tiene un formato válido");
                    datosInvalidos = true;
                }
                if (celular.Length > LimitesFirmaMasiva.MaxCelular)
                {
                    observaciones.Add($"CELULAR supera {LimitesFirmaMasiva.MaxCelular} caracteres");
                    datosInvalidos = true;
                }
            }
            if (!string.IsNullOrWhiteSpace(correoCopia) && !EsCorreoValido(correoCopia))
            {
                // La pantalla no muestra la columna CORREO_COPIA, por eso el valor va en la observación.
                observaciones.Add($"CORREO_COPIA no tiene un formato válido: {correoCopia}");
                datosInvalidos = true;
            }
            if (correoCopia?.Length > LimitesFirmaMasiva.MaxCorreo)
            {
                observaciones.Add($"CORREO_COPIA supera {LimitesFirmaMasiva.MaxCorreo} caracteres");
                datosInvalidos = true;
            }

            var identificacionDuplicada = !string.IsNullOrWhiteSpace(identificacion)
                && !identificaciones.Add(identificacion);
            string? archivoPdf = null;
            var estadoPdf = EstadoFilaCarga.Listo;

            if (identificacionDuplicada)
            {
                observaciones.Add("La IDENTIFICACION está duplicada");
            }
            else if (!string.IsNullOrWhiteSpace(identificacion) || !string.IsNullOrWhiteSpace(fila.Archivo))
            {
                var coincidencias = BuscarPdf(fila.Archivo, identificacion, pdfs);
                if (coincidencias.Count == 0)
                {
                    observaciones.Add("No se encontró un PDF para la fila");
                    estadoPdf = EstadoFilaCarga.SinPdf;
                }
                else if (coincidencias.Count > 1)
                {
                    observaciones.Add($"Se encontraron varios PDFs: {string.Join(", ", coincidencias)}");
                    estadoPdf = EstadoFilaCarga.PdfAmbiguo;
                }
                else
                {
                    archivoPdf = coincidencias[0];
                    if (!pdfsUsados.Add(archivoPdf))
                    {
                        observaciones.Add("El PDF ya fue asignado a otra fila");
                        estadoPdf = EstadoFilaCarga.Duplicado;
                    }
                    if (tamanosPdf[archivoPdf] > LimitesFirmaMasiva.MaxTamanoPdfBytes)
                    {
                        observaciones.Add(
                            $"El PDF supera el tamaño máximo de {LimitesFirmaMasiva.MaxTamanoPdfBytes / (1024 * 1024)} MB");
                        datosInvalidos = true;
                    }
                }
            }

            var estado = identificacionDuplicada || estadoPdf == EstadoFilaCarga.Duplicado
                ? EstadoFilaCarga.Duplicado
                : datosInvalidos
                    ? EstadoFilaCarga.DatosInvalidos
                    : estadoPdf;

            resultados.Add(new FilaCargaRespuestaDto
            {
                Fila = fila.NumeroFila,
                Identificacion = identificacion,
                Nombres = nombres,
                Correo = correo,
                Celular = string.IsNullOrEmpty(celular) ? null : celular,
                CorreoCopia = string.IsNullOrWhiteSpace(correoCopia) ? null : correoCopia,
                Codigo = string.IsNullOrWhiteSpace(codigo) ? null : codigo,
                ArchivoPdf = archivoPdf,
                Estado = estado,
                Observaciones = observaciones
            });
        }

        return new ResultadoCruceFirmaMasiva(
            resultados,
            pdfs.Where(pdf => !pdfsUsados.Contains(pdf)).ToList());
    }

    private static List<string> BuscarPdf(string? archivo, string identificacion, IReadOnlyList<string> pdfs)
    {
        if (!string.IsNullOrWhiteSpace(archivo))
        {
            var nombre = archivo.Trim();
            if (!nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                nombre += ".pdf";

            return pdfs.Where(pdf => string.Equals(pdf, nombre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var nombreExacto = identificacion + ".pdf";
        return pdfs.Where(pdf => string.Equals(pdf, nombreExacto, StringComparison.OrdinalIgnoreCase)
                || (pdf.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                    && pdf[..^4].EndsWith("-" + identificacion, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>
    /// Quita espacios y guiones; el resultado es el valor que se devuelve y se valida.
    /// </summary>
    private static string NormalizarCelular(string celular) =>
        new(celular.Where(caracter => !char.IsWhiteSpace(caracter) && caracter != '-').ToArray());

    /// <summary>
    /// Solo dígitos, con un + opcional al inicio.
    /// </summary>
    private static bool EsCelularValido(string celular)
    {
        var digitos = celular.StartsWith('+') ? celular[1..] : celular;
        return digitos.Length > 0 && digitos.All(char.IsAsciiDigit);
    }

    private static bool EsCorreoValido(string correo) => FormatoCorreo.IsMatch(correo);
}

public sealed record ResultadoCruceFirmaMasiva(
    IReadOnlyList<FilaCargaRespuestaDto> Filas,
    IReadOnlyList<string> PdfSinFila);
