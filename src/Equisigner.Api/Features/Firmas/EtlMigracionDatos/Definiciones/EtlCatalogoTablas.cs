using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Certificado;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Features.Firmas.UsuarioPortal;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.Definiciones;

/// <summary>
/// Catalogo central de todas las definiciones ETL de migracion Equisigner. Agrega las
/// definiciones de cada modulo y las ordena topologicamente por <see cref="IEtlDefinicionTabla.Fase"/>
/// y luego por <see cref="IEtlDefinicionTabla.NumeroPaso"/> para respetar dependencias de FK.
/// </summary>
public static class EtlCatalogoTablas
{
    /// <summary>Selecciona una tabla destino por nombre simple o el catalogo completo con exclusiones.</summary>
    public static IReadOnlyList<IEtlDefinicionTabla> ObtenerSeleccion(string? nombreTabla, IReadOnlyList<string>? tablasExcluidas = null)
    {
        var definiciones = ObtenerTodasOrdenadas();
        IEtlDefinicionTabla Resolver(string nombre)
        {
            var definicion = definiciones.FirstOrDefault(d =>
                string.Equals(d.NombreSimpleDestino, nombre?.Trim(), StringComparison.OrdinalIgnoreCase));
            return definicion ?? throw new ReglaNegocioException(
                $"El nombre de tabla no es valido. Use un nombre destino sin esquema: {string.Join(", ", definiciones.Select(d => d.NombreSimpleDestino))}.");
        }

        if (nombreTabla is not null)
        {
            if (tablasExcluidas is { Count: > 0 })
                throw new ReglaNegocioException("No se puede combinar nombreTabla con tablasExcluidas.");
            return [Resolver(nombreTabla)];
        }

        var exclusiones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var nombre in tablasExcluidas ?? [])
            exclusiones.Add(Resolver(nombre).NombreSimpleDestino);

        return definiciones.Where(d => !exclusiones.Contains(d.NombreSimpleDestino)).ToList();
    }

    /// <summary>Obtiene las definiciones ordenadas para una migracion completa.</summary>
    public static IReadOnlyList<IEtlDefinicionTabla> ObtenerTodasOrdenadas()
    {
        IEtlDefinicionTabla[] definiciones =
        [
            .. EstadoEtlDefiniciones.Definiciones,
            .. AplicacionEtlDefiniciones.Definiciones,
            .. TipoEtlDefiniciones.Definiciones,
            .. CertificadoEtlDefiniciones.Definiciones,
            .. ClienteEtlDefiniciones.Definiciones,
            .. CatalogoCredencialEtlDefiniciones.Definiciones,
            .. UsuarioPortalEtlDefiniciones.Definiciones,
            .. MenuEtlDefiniciones.Definiciones,
            .. UsuarioPortalMenuEtlDefiniciones.Definiciones,
            .. EntidadEtlDefiniciones.Definiciones,
            .. SolicitudEtlDefiniciones.Definiciones,
            .. SolicitudDetalleEtlDefiniciones.Definiciones,
            .. DocumentoEtlDefiniciones.Definiciones,
        ];

        return definiciones
            .OrderBy(d => d.Fase)
            .ThenBy(d => d.NumeroPaso)
            .ToList();
    }
}
