namespace Equisigner.Core.Dominio;

/// <summary>
/// Contrato de auditoría para entidades que registran creación y modificación.
/// Los campos de usuario son de tipo <see cref="Guid"/> para integración con el servicio de sesión.
/// </summary>
public interface IAuditable
{
    /// <summary>Fecha y hora de creación del registro (hora Ecuador UTC-5).</summary>
    DateTime FechaCreacion { get; set; }

    /// <summary>Identificador del usuario que creó el registro.</summary>
    Guid CreadoPor { get; set; }

    /// <summary>Fecha y hora de la última modificación del registro (hora Ecuador UTC-5).</summary>
    DateTime? FechaModificacion { get; set; }

    /// <summary>Identificador del usuario que realizó la última modificación.</summary>
    Guid? ModificadoPor { get; set; }
}
