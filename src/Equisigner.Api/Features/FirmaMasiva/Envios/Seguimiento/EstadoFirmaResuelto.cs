namespace Equisigner.Features.FirmaMasiva.Envios.Seguimiento;

/// <summary>
/// Estado de firma resuelto para una fila del lote que tiene solicitud en EquiSigner.
/// FechaEstado es la FechaIngreso de la última solicitud (solo Firmado, Rechazado y Otro), MotivoRechazo solo
/// viene en Rechazado y FechaVigencia es la de la solicitud original.
/// </summary>
public sealed record EstadoFirmaResuelto(
    Guid LoteId,
    Guid SolicitudId,
    EstadoFirmaDetalle Estado,
    string Descripcion,
    DateTime? FechaEstado,
    string MotivoRechazo,
    DateTime? FechaVigencia);
