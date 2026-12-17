namespace Equisigner.Core.Excepciones;

/// <summary>
/// Excepción lanzada cuando una operación viola una regla de negocio del dominio.
/// El middleware la captura y retorna HTTP 400 Bad Request.
/// </summary>
public class ReglaNegocioException : Exception
{
    public ReglaNegocioException(string mensaje) : base(mensaje) { }
}
