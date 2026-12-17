namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// PDF disponible en la carpeta de entrada: nombre de archivo y tamaño en bytes.
/// </summary>
public sealed record ArchivoPdfEntrada(string Nombre, long Tamano);
