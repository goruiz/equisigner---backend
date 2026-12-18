using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Vista pública (reducida y con datos enmascarados) de una solicitud, identificada por el Guid del enlace de firma.</summary>
public class ConsultarFirmaPublicaManejador(IFabricaContextoBaseDatos fabricaContexto, ResolverFirmaPublicaManejador resolver)
{
    public async Task<FirmaPublicaDto> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var contexto = await resolver.EjecutarAsync(db, guid, cancellationToken);

        var documentos = new List<DocumentoFirmaPublicaDto>();
        if (contexto.Estado is EstadoFirmaPublica.Pendiente or EstadoFirmaPublica.Firmada)
        {
            documentos = (await db.Documentos.AsNoTracking()
                    .Where(d => d.SolicitudId == contexto.Efectiva.Id && d.Activo)
                    .OrderBy(d => d.FechaCreacion).ThenBy(d => d.Nombre)
                    .Select(d => new { d.Id, d.Nombre, d.Extension })
                    .ToListAsync(cancellationToken))
                .Select(d => new DocumentoFirmaPublicaDto { Id = d.Id, Nombre = d.Nombre, Extension = d.Extension.TrimStart('.') })
                .ToList();
        }

        var raiz = contexto.Raiz;
        var esResultado = contexto.Estado is EstadoFirmaPublica.Firmada or EstadoFirmaPublica.Rechazada or EstadoFirmaPublica.Anulada;
        var nombre = contexto.Cliente is null
            ? null
            : string.Join(' ', new[] { contexto.Cliente.Nombres, contexto.Cliente.ApellidoPaterno, contexto.Cliente.ApellidoMaterno }
                .Where(p => !string.IsNullOrWhiteSpace(p))).Trim();

        return new FirmaPublicaDto
        {
            Id = raiz.Id,
            Estado = contexto.Estado,
            Entidad = raiz.Entidad?.Descripcion,
            NombreFirmante = string.IsNullOrWhiteSpace(nombre) ? null : nombre,
            IdentificacionEnmascarada = Enmascarar.Identificacion(raiz.Identificacion),
            EmailEnmascarado = Enmascarar.Email(raiz.Email),
            FechaVigencia = raiz.FechaVigencia,
            FechaResultado = esResultado ? contexto.Efectiva.FechaIngreso : null,
            MotivoRechazo = contexto.Estado == EstadoFirmaPublica.Rechazada ? contexto.Efectiva.MotivoRechazo : null,
            RequiereOtp = contexto.RequiereOtp,
            PuedeFirmar = contexto.Estado == EstadoFirmaPublica.Pendiente && documentos.Count > 0,
            Documentos = documentos
        };
    }
}

/// <summary>Enmascarado de datos personales para la vista pública.</summary>
public static class Enmascarar
{
    /// <summary>Deja visibles los 3 últimos caracteres (<c>*******123</c>).</summary>
    public static string Identificacion(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
        var limpio = valor.Trim();
        return limpio.Length <= 3 ? new string('*', limpio.Length) : new string('*', limpio.Length - 3) + limpio[^3..];
    }

    /// <summary>Deja visible la primera letra del usuario y el dominio (<c>o***@dominio.com</c>).</summary>
    public static string Email(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
        var limpio = valor.Trim();
        var arroba = limpio.IndexOf('@');
        if (arroba <= 0) return new string('*', Math.Min(limpio.Length, 6));
        return limpio[0] + "***" + limpio[arroba..];
    }
}
