namespace Equisigner.Core.Dominio;

/// <summary>
/// Contrato de borrado lógico para entidades que no se eliminan físicamente de la base de datos.
/// </summary>
public interface ISoftDelete
{
    /// <summary>Indica si el registro ha sido eliminado lógicamente.</summary>
    bool EsEliminado { get; set; }

    /// <summary>Fecha y hora en que el registro fue eliminado lógicamente (hora Ecuador UTC-5).</summary>
    DateTime? FechaEliminacion { get; set; }

    /// <summary>Identificador del usuario que realizó la eliminación lógica.</summary>
    Guid? EliminadoPor { get; set; }
}
