using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.FirmaMasiva.Envios.Seguimiento;

/// <summary>
/// Resuelve, en una sola consulta de solo lectura, el estado de firma de filas de lote leyendo Equisigner.Solicitud.
/// EquiSigner no actualiza la solicitud original: al firmar o rechazar inserta una fila nueva con
/// IdDependiente = Id original. El estado vigente es el de la última fila con ese IdDependiente
/// (FechaIngreso descendente, Id para desempatar). No lee Documento ni contenido de PDFs.
/// </summary>
public static class ConsultaEstadoFirmaFirmaMasiva
{
    public const string DescripcionSolicitudNoEncontrada = "Solicitud no encontrada en EquiSigner";

    /// <summary>
    /// Estado de firma de las filas indicadas que tienen SolicitudId; las que no tienen no aparecen (SinSolicitud).
    /// <c>detalles</c> debe ser una consulta del mismo contexto <c>db</c>, ya filtrada por lote.
    /// </summary>
    public static async Task<IReadOnlyList<EstadoFirmaResuelto>> ObtenerAsync(
        BddEquisignerContext db,
        IQueryable<LoteFirmaMasivaDetalleEntidad> detalles)
    {
        var filas = await ConstruirConsulta(db, detalles).ToListAsync();
        var ahora = FechaEcuador.Ahora;
        return filas.Select(fila => Resolver(fila, ahora)).ToList();
    }

    /// <summary>
    /// Consulta EF (expuesta para revisar el SQL generado con ToQueryString). La forma SelectMany + Take(1) +
    /// DefaultIfEmpty se traduce a OUTER APPLY (SELECT TOP(1) ...) por fila del lote; un FirstOrDefault en la
    /// proyección se traduciría a ROW_NUMBER sobre toda la tabla Solicitud.
    /// </summary>
    public static IQueryable<FilaEstadoFirma> ConstruirConsulta(
        BddEquisignerContext db,
        IQueryable<LoteFirmaMasivaDetalleEntidad> detalles)
    {
        return
            from detalle in detalles.AsNoTracking().Where(detalle => detalle.SolicitudId != null)
            from ultima in db.Solicitudes
                .AsNoTracking()
                .Where(solicitud => solicitud.IdDependiente == detalle.SolicitudId)
                .OrderByDescending(solicitud => solicitud.FechaIngreso)
                .ThenByDescending(solicitud => solicitud.Id)
                .Select(solicitud => new UltimaSolicitudFirma
                {
                    Id = solicitud.Id,
                    EstadoIdLegacy = solicitud.Estado!.IdLegacy,
                    DescripcionEstado = solicitud.Estado.Descripcion,
                    SolicitudValida = solicitud.SolicitudValida,
                    FechaIngreso = (DateTime?)solicitud.FechaIngreso,
                    FechaVigencia = (DateTime?)solicitud.FechaVigencia,
                    MotivoRechazo = solicitud.MotivoRechazo
                })
                .Take(1)
                .DefaultIfEmpty()
            select new FilaEstadoFirma
            {
                LoteId = detalle.LoteId,
                SolicitudId = detalle.SolicitudId!.Value,
                FechaVigenciaOriginal = db.Solicitudes
                    .Where(solicitud => solicitud.Id == detalle.SolicitudId)
                    .Select(solicitud => (DateTime?)solicitud.FechaVigencia)
                    .FirstOrDefault(),
                Ultima = ultima
            };
    }

    private static EstadoFirmaResuelto Resolver(FilaEstadoFirma fila, DateTime ahora)
    {
        var ultima = fila.Ultima;
        if (ultima?.Id is null)
        {
            return new EstadoFirmaResuelto(fila.LoteId, fila.SolicitudId, EstadoFirmaDetalle.Otro,
                DescripcionSolicitudNoEncontrada, null, null, fila.FechaVigenciaOriginal);
        }

        var (estado, conFecha) = ultima.EstadoIdLegacy switch
        {
            ConstantesLegacy.Estados.Firmado => (EstadoFirmaDetalle.Firmado, true),
            ConstantesLegacy.Estados.Rechazado => (EstadoFirmaDetalle.Rechazado, true),
            ConstantesLegacy.Estados.Guardado when ultima.SolicitudValida == 1 => (EstadoFirmaDetalle.EnProcesoFirma, false),
            ConstantesLegacy.Estados.Guardado when ultima.FechaVigencia >= ahora => (EstadoFirmaDetalle.PendienteFirma, false),
            ConstantesLegacy.Estados.Guardado => (EstadoFirmaDetalle.Vencido, false),
            _ => (EstadoFirmaDetalle.Otro, true)
        };

        return new EstadoFirmaResuelto(
            fila.LoteId,
            fila.SolicitudId,
            estado,
            ultima.DescripcionEstado,
            conFecha ? ultima.FechaIngreso : null,
            estado == EstadoFirmaDetalle.Rechazado && !string.IsNullOrWhiteSpace(ultima.MotivoRechazo)
                ? ultima.MotivoRechazo
                : null,
            fila.FechaVigenciaOriginal);
    }

    public sealed class FilaEstadoFirma
    {
        public Guid LoteId { get; init; }
        public Guid SolicitudId { get; init; }
        public DateTime? FechaVigenciaOriginal { get; init; }

        /// <summary>
        /// Sin ninguna solicitud con ese IdDependiente, es null o su Id es null.
        /// </summary>
        public UltimaSolicitudFirma Ultima { get; init; }
    }

    public sealed class UltimaSolicitudFirma
    {
        // Todas anulables: sin ninguna solicitud, OUTER APPLY devuelve NULL en cada columna y EF construye igual
        // el objeto. Id null indica ese caso.
        public Guid? Id { get; init; }
        public long? EstadoIdLegacy { get; init; }
        public string DescripcionEstado { get; init; }
        public int? SolicitudValida { get; init; }
        public DateTime? FechaIngreso { get; init; }
        public DateTime? FechaVigencia { get; init; }
        public string MotivoRechazo { get; init; }
    }
}
