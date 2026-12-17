namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

/// <summary>
/// Sobre de respuesta compatible con el patron legacy <c>IRespuesta&lt;T&gt;</c>
/// (equisigner_api.Utilitarios.Respuesta), usado para que el front Angular legado
/// (consumidor de <c>Gestion/Solicitud/Buscar/Guid</c>) siga funcionando sin cambios.
/// </summary>
public class RespuestaEnvelopeDto<T>
{
    public int Codigo { get; set; }
    public string? Mensaje { get; set; }
    public T? Datos { get; set; }
}
