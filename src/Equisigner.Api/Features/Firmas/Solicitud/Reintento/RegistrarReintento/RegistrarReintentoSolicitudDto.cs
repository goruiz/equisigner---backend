namespace Equisigner.Features.Firmas.Solicitud.Reintento.RegistrarReintento;

/// <summary>
/// Datos de entrada para registrar/actualizar un reintento de firma, equivalente al legacy
/// <c>modeloReintento.Gestionar(Entidades.Reintento reintento, int tipo)</c> (Modelos/Reintento.cs).
/// Debe indicarse exactamente uno de <see cref="SolicitudId"/> o <see cref="SolicitudDetalleId"/>,
/// segun el <see cref="Tipo"/> legacy (1 = Solicitud, otro = SolicitudDetalle).
/// </summary>
public class RegistrarReintentoSolicitudDto
{
    /// <summary>1 = por SolicitudId (individual/maestra), otro valor = por SolicitudDetalleId (masiva).</summary>
    public required int Tipo { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? SolicitudDetalleId { get; set; }
    public required string Trama { get; set; }
    public required string Error { get; set; }
}
