using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Resultado de resolver el estado de un enlace de firma.</summary>
/// <param name="Raiz">Solicitud original (la que identifica el enlace).</param>
/// <param name="Efectiva">Registro que define el resultado: la fila Firmado/Rechazado/Anulado si existe; si no, la original.</param>
/// <param name="Estado">Estado resuelto del enlace.</param>
/// <param name="Cliente">Cliente asociado a la identificación, si existe.</param>
public sealed record ContextoFirmaPublica(SolicitudEntidad Raiz, SolicitudEntidad Efectiva, EstadoFirmaPublica Estado, ClienteEntidad? Cliente)
{
    public bool RequiereOtp => Raiz.Entidad?.Otp == 1;
}

/// <summary>
/// Determina el estado de una solicitud individual a partir del Guid del enlace. El enlace es el <c>Id</c> de la solicitud original;
/// firmar, rechazar o anular no modifican esa fila (salvo <c>SolicitudValida = 1</c>): crean una fila hija con
/// <c>IdDependiente = Id original</c> y el estado resultante (Firmado, Rechazado, Cancelado). Por eso el estado se deduce de la original y sus hijas.
/// </summary>
public class ResolverFirmaPublicaManejador
{
    private static readonly string[] EstadosPendientes = [CodigosCatalogo.Estados.Guardado, CodigosCatalogo.Estados.Enviado];

    public async Task<ContextoFirmaPublica> EjecutarAsync(BddEquisignerContext db, Guid guid, CancellationToken cancellationToken = default)
    {
        var raiz = await db.Solicitudes.AsNoTracking()
            .Include(s => s.Estado).Include(s => s.Entidad).Include(s => s.Tipo)
            .FirstOrDefaultAsync(s => s.Id == guid, cancellationToken)
            ?? throw new NotFoundAppException("No se encontró la solicitud de firma indicada.");

        // Las solicitudes maestras (firma masiva) no se firman desde este enlace.
        if (raiz.Tipo?.Codigo == CodigosCatalogo.Tipos.Maestra)
            throw new NotFoundAppException("No se encontró la solicitud de firma indicada.");

        var hijas = await db.Solicitudes.AsNoTracking().Include(s => s.Estado)
            .Where(s => s.IdDependiente == guid && s.Id != guid)
            .ToListAsync(cancellationToken);
        var candidatas = hijas.Prepend(raiz).ToList();

        SolicitudEntidad? Con(string codigoEstado) => candidatas
            .Where(s => s.Estado?.Codigo == codigoEstado)
            .OrderByDescending(s => s.FechaIngreso)
            .FirstOrDefault();

        var cliente = await db.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Identificacion == raiz.Identificacion && !c.EsEliminado, cancellationToken);

        if (Con(CodigosCatalogo.Estados.Firmado) is { } firmada)
            return new(raiz, firmada, EstadoFirmaPublica.Firmada, cliente);
        if (Con(CodigosCatalogo.Estados.Rechazado) is { } rechazada)
            return new(raiz, rechazada, EstadoFirmaPublica.Rechazada, cliente);
        if (Con(CodigosCatalogo.Estados.Cancelado) is { } anulada)
            return new(raiz, anulada, EstadoFirmaPublica.Anulada, cliente);

        if (raiz.Estado?.Codigo is not { } codigoEstado || !EstadosPendientes.Contains(codigoEstado) || raiz.SolicitudValida == 1)
            return new(raiz, raiz, EstadoFirmaPublica.NoDisponible, cliente);

        if (FechaEcuador.Ahora > raiz.FechaVigencia)
            return new(raiz, raiz, EstadoFirmaPublica.Vencida, cliente);

        return new(raiz, raiz, EstadoFirmaPublica.Pendiente, cliente);
    }

    public static string MensajeNoDisponible(EstadoFirmaPublica estado) => estado switch
    {
        EstadoFirmaPublica.Firmada => "El documento ya fue firmado.",
        EstadoFirmaPublica.Rechazada => "La solicitud fue rechazada.",
        EstadoFirmaPublica.Anulada => "La solicitud fue anulada.",
        EstadoFirmaPublica.Vencida => "La solicitud venció; solicite una nueva.",
        _ => "La solicitud ya no está disponible para esta acción."
    };
}
