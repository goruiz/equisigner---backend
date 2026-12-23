namespace Equisigner.Core.Excepciones;

/// <summary>
/// ECLISOFT no se pudo contactar (sin conexión, URL inválida o tiempo agotado). <see cref="Exception.Message"/> es el texto
/// apto para el firmante; <see cref="Detalle"/> dice el paso, la URL y el motivo técnico (va al log y, en Development, a la respuesta).
/// </summary>
public class EclisoftNoDisponibleException(string detalle, Exception? causa = null)
    : Exception("El servicio de firma electrónica no está disponible en este momento. Intente nuevamente en unos minutos.", causa)
{
    public string Detalle { get; } = detalle;
}
