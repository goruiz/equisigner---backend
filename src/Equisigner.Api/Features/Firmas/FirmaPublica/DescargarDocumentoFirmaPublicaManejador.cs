using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Entrega el PDF de un documento solo si pertenece a la solicitud del enlace (la original o su registro firmado).</summary>
public class DescargarDocumentoFirmaPublicaManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ResolverFirmaPublicaManejador resolver,
    DescargarDocumentoManejador descarga)
{
    public async Task<(byte[] Contenido, string Nombre)> EjecutarAsync(Guid guid, Guid documentoId, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var contexto = await resolver.EjecutarAsync(db, guid, cancellationToken);
        if (contexto.Estado is not (EstadoFirmaPublica.Pendiente or EstadoFirmaPublica.Firmada))
            throw new NotFoundAppException("No se encontró el documento solicitado.");

        var documento = await db.Documentos.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.SolicitudId == contexto.Efectiva.Id && d.Activo, cancellationToken)
            ?? throw new NotFoundAppException("No se encontró el documento solicitado.");

        var (contenido, nombre, extension) = await descarga.EjecutarAsync(documento.Id);
        if (contenido is null)
            throw new NotFoundAppException("No se encontró el documento solicitado.");

        var ext = string.IsNullOrWhiteSpace(extension) ? "pdf" : extension.TrimStart('.');
        return (contenido, $"{nombre}.{ext}");
    }
}
