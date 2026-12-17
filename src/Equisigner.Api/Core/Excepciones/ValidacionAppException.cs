using FluentValidation.Results;

namespace Equisigner.Core.Excepciones;

/// <summary>
/// Excepción lanzada cuando una solicitud no supera las reglas de validación de FluentValidation.
/// El middleware la captura y retorna HTTP 400 Bad Request con los errores detallados.
/// </summary>
public class ValidacionAppException : Exception
{
    /// <summary>Lista de errores de validación.</summary>
    public IReadOnlyList<string> Errores { get; }

    public ValidacionAppException(IList<ValidationFailure> fallos)
        : base("La solicitud contiene errores de validación.")
    {
        Errores = fallos.Select(f => f.ErrorMessage).ToList().AsReadOnly();
    }

    public ValidacionAppException(IEnumerable<string> errores)
        : base("La solicitud contiene errores de validación.")
    {
        Errores = errores.ToList().AsReadOnly();
    }

    public ValidacionAppException(string mensaje)
        : base(mensaje)
    {
        Errores = new List<string> { mensaje }.AsReadOnly();
    }
}
