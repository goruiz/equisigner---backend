namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>Se notifica cuando una solicitud queda firmada (o ya lo estaba y se vuelve a pedir su firma).
/// Las implementaciones deben ser idempotentes; sus errores no afectan a la firma.</summary>
public interface IObservadorSolicitudFirmada
{
    Task SolicitudFirmadaAsync(SolicitudFirmadaEvento evento, CancellationToken cancellationToken);
}

/// <param name="SolicitudOriginalId">Guid recibido en /firmar (IdDependiente de la firmada).</param>
/// <param name="SolicitudFirmadaId">Id de la fila Firmado, dueña de los Documento firmados.</param>
/// <param name="EntidadId">Id (Guid) de la entidad de firma.</param>
/// <param name="EsReintento">true cuando la solicitud ya estaba firmada (salida temprana).</param>
public sealed record SolicitudFirmadaEvento(Guid SolicitudOriginalId, Guid SolicitudFirmadaId, Guid EntidadId, bool EsReintento);
