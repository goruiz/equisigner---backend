namespace Equisigner.Features.FirmaMasiva.Envios.Seguimiento;

/// <summary>
/// Conteos de estado de firma de un lote. Las filas SinSolicitud no cuentan.
/// </summary>
public sealed record ConteosEstadoFirma(
    int Firmados,
    int Rechazados,
    int Vencidos,
    int PendientesFirma,
    int OtrosEstadosFirma)
{
    public static ConteosEstadoFirma Vacio { get; } = new(0, 0, 0, 0, 0);

    public static ConteosEstadoFirma Contar(IEnumerable<EstadoFirmaDetalle> estados)
    {
        var lista = estados.ToList();
        return new ConteosEstadoFirma(
            lista.Count(estado => estado == EstadoFirmaDetalle.Firmado),
            lista.Count(estado => estado == EstadoFirmaDetalle.Rechazado),
            lista.Count(estado => estado == EstadoFirmaDetalle.Vencido),
            lista.Count(estado => estado is EstadoFirmaDetalle.PendienteFirma or EstadoFirmaDetalle.EnProcesoFirma),
            lista.Count(estado => estado == EstadoFirmaDetalle.Otro));
    }
}
