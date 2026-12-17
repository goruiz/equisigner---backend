namespace Equisigner.Core.Excepciones;

/// <summary>
/// Excepción lanzada cuando un recurso solicitado no existe en la base de datos.
/// El middleware la captura y retorna HTTP 404 Not Found.
/// </summary>
public class NotFoundAppException : Exception
{
    public NotFoundAppException(string recurso, object identificador)
        : base($"No se encontró '{recurso}' con el identificador '{identificador}'.") { }

    public NotFoundAppException(string mensaje) : base(mensaje) { }
}
