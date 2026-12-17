using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Envios.Seguimiento;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;

/// <summary>
/// Lista los lotes de Firma Masiva (bandeja), del más reciente al más antiguo, sin cargar sus detalles,
/// con los conteos de estado de firma de cada lote de la página.
/// </summary>
public sealed class ObtenerLotesFirmaMasivaPaginadoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<ObtenerLotesFirmaMasivaPaginadoSolicitudDto> validador)
{
    public async Task<ObtenerLotesFirmaMasivaPaginadoRespuestaDto> EjecutarAsync(
        ObtenerLotesFirmaMasivaPaginadoSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = db.LotesFirmaMasiva
            .AsNoTracking()
            .Where(lote => !lote.EsEliminado);

        if (solicitud.EntidadId.HasValue)
            consulta = consulta.Where(lote => lote.EntidadId == solicitud.EntidadId.Value);

        if (ObtenerLotesFirmaMasivaPaginadoValidador.TryParseEstado(solicitud.Estado, out var estado))
            consulta = consulta.Where(lote => lote.Estado == estado);

        if (solicitud.FechaDesde.HasValue)
        {
            var desde = solicitud.FechaDesde.Value.Date;
            consulta = consulta.Where(lote => lote.FechaCreacion >= desde);
        }

        if (solicitud.FechaHasta.HasValue)
        {
            var hastaExclusivo = solicitud.FechaHasta.Value.Date.AddDays(1);
            consulta = consulta.Where(lote => lote.FechaCreacion < hastaExclusivo);
        }

        if (!string.IsNullOrWhiteSpace(solicitud.Texto))
        {
            // ToLower en ambos lados: no depende de la intercalación de la base.
            var texto = solicitud.Texto.Trim().ToLower();
            consulta = consulta.Where(lote =>
                lote.Descripcion.ToLower().Contains(texto)
                || lote.NombreArchivoExcel.ToLower().Contains(texto)
                || (lote.UsuarioEmail != null && lote.UsuarioEmail.ToLower().Contains(texto)));
        }

        var totalRecords = await consulta.CountAsync();

        var data = await consulta
            .OrderByDescending(lote => lote.FechaCreacion)
            .ApplyPaging(solicitud.PageNumber ?? 1, solicitud.PageSize ?? 0)
            .Select(lote => new LoteFirmaMasivaResumenDto
            {
                Id = lote.Id,
                EntidadId = lote.EntidadId,
                EntidadDescripcion = lote.Entidad!.Descripcion,
                Descripcion = lote.Descripcion,
                NombreArchivoExcel = lote.NombreArchivoExcel,
                Estado = lote.Estado,
                EnProceso = lote.EnProceso,
                TotalDocumentos = lote.TotalDocumentos,
                Enviados = lote.Enviados,
                Errores = lote.Errores,
                UsuarioEmail = lote.UsuarioEmail,
                FechaCreacion = lote.FechaCreacion,
                FechaInicioProceso = lote.FechaInicioProceso,
                FechaFinProceso = lote.FechaFinProceso
            })
            .ToListAsync();

        await AgregarConteosEstadoFirmaAsync(db, data);

        return new ObtenerLotesFirmaMasivaPaginadoRespuestaDto
        {
            TotalRecords = totalRecords,
            Data = data
        };
    }

    /// <summary>
    /// Una sola consulta para todos los lotes de la página (no una por lote).
    /// </summary>
    private static async Task AgregarConteosEstadoFirmaAsync(
        BddEquisignerContext db,
        IReadOnlyList<LoteFirmaMasivaResumenDto> lotes)
    {
        if (lotes.Count == 0)
            return;

        var loteIds = lotes.Select(lote => lote.Id).ToList();
        var estadosPorLote = (await ConsultaEstadoFirmaFirmaMasiva.ObtenerAsync(
                db, db.LotesFirmaMasivaDetalle.Where(detalle => loteIds.Contains(detalle.LoteId))))
            .ToLookup(estado => estado.LoteId, estado => estado.Estado);

        foreach (var lote in lotes)
        {
            var conteos = ConteosEstadoFirma.Contar(estadosPorLote[lote.Id]);
            lote.Firmados = conteos.Firmados;
            lote.Rechazados = conteos.Rechazados;
            lote.Vencidos = conteos.Vencidos;
            lote.PendientesFirma = conteos.PendientesFirma;
            lote.OtrosEstadosFirma = conteos.OtrosEstadosFirma;
        }
    }
}
