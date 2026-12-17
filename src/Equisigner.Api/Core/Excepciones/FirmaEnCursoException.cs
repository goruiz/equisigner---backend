namespace Equisigner.Core.Excepciones;

/// <summary>Indica que otra instancia esta procesando la firma.</summary>
public class FirmaEnCursoException(string mensaje) : Exception(mensaje);
