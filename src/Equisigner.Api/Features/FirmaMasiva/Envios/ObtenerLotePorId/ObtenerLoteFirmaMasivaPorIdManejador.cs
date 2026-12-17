using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Envios.Seguimiento;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotePorId;

/// <summary>
/// Consulta un lote de Firma Masiva con sus filas y el estado de firma de cada una en EquiSigner.
/// </summary>
public sealed class ObtenerLoteFirmaMasivaPorIdManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    /// <exception cref="NotFoundAppException">Se lanza si el lote no existe o fue eliminado.</exception>
    public async Task<ObtenerLoteFirmaMasivaPorIdRespuestaDto> EjecutarAsync(Guid id)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var lote = await db.LotesFirmaMasiva
            .AsNoTracking()
            .Where(lote => lote.Id == id && !lote.EsEliminado)
            .Select(lote => new ObtenerLoteFirmaMasivaPorIdRespuestaDto
            {
                Id = lote.Id,
                EntidadId = lote.EntidadId,
                EntidadDescripcion = lote.Entidad!.Descripcion,
                Descripcion = lote.Descripcion,
                Estado = lote.Estado,
                TotalDocumentos = lote.TotalDocumentos,
                Enviados = lote.Enviados,
                Errores = lote.Errores,
                UsuarioEmail = lote.UsuarioEmail,
                FechaCreacion = lote.FechaCreacion,
                FechaInicioProceso = lote.FechaInicioProceso,
                FechaFinProceso = lote.FechaFinProceso,
                CopiadosSalida = lote.Detalles.Count(detalle => detalle.CopiadoSalida),
                Detalles = lote.Detalles
                    .OrderBy(detalle => detalle.FilaExcel)
                    .Select(detalle => new LoteFirmaMasivaDetalleRespuestaDto
                    {
                        FilaExcel = detalle.FilaExcel,
                        Identificacion = detalle.Identificacion,
                        Nombres = detalle.Nombres,
                        Correo = detalle.Correo,
                        Celular = detalle.Celular,
                        ArchivoPdf = detalle.ArchivoPdf,
                        Estado = detalle.Estado,
                        SolicitudId = detalle.SolicitudId,
                        Error = detalle.Error,
                        FechaEnvio = detalle.FechaEnvio,
                        CopiadoSalida = detalle.CopiadoSalida,
                        FechaCopiadoSalida = detalle.FechaCopiadoSalida
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException("LoteFirmaMasiva", id);

        var estadosFirma = (await ConsultaEstadoFirmaFirmaMasiva.ObtenerAsync(
                db, db.LotesFirmaMasivaDetalle.Where(detalle => detalle.LoteId == id)))
            .ToDictionary(estado => estado.SolicitudId);

        foreach (var detalle in lote.Detalles)
        {
            if (detalle.SolicitudId is null || !estadosFirma.TryGetValue(detalle.SolicitudId.Value, out var estadoFirma))
            {
                detalle.EstadoFirma = EstadoFirmaDetalle.SinSolicitud;
                continue;
            }

            detalle.EstadoFirma = estadoFirma.Estado;
            detalle.DescripcionEstadoFirma = estadoFirma.Descripcion;
            detalle.FechaEstadoFirma = estadoFirma.FechaEstado;
            detalle.MotivoRechazo = estadoFirma.MotivoRechazo;
            detalle.FechaVigencia = estadoFirma.FechaVigencia;
        }

        var conteos = ConteosEstadoFirma.Contar(estadosFirma.Values.Select(estado => estado.Estado));
        lote.Firmados = conteos.Firmados;
        lote.Rechazados = conteos.Rechazados;
        lote.Vencidos = conteos.Vencidos;
        lote.PendientesFirma = conteos.PendientesFirma;
        lote.OtrosEstadosFirma = conteos.OtrosEstadosFirma;

        return lote;
    }
}
