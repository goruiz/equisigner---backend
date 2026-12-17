using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Infrastructure.AlmacenDocumentos;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>Armado comun de la respuesta de los endpoints de ultimo estado.</summary>
public static class BuscarUltimoEstadoSolicitudMapeo
{
    /// <summary>Equivalente a <c>Utilitarios.VerificarPDF</c> del legacy, sobre los bytes del documento.</summary>
    public static bool EsPdf(byte[] contenido) =>
        contenido.Length >= 4 && contenido[0] == '%' && contenido[1] == 'P' && contenido[2] == 'D' && contenido[3] == 'F';

    public static async Task<BuscarUltimoEstadoSolicitudDatosDto> ConstruirAsync(
        BddEquisignerContext dbContext,
        IAlmacenDocumentos almacenDocumentos,
        SolicitudEntidad s,
        bool incluirIdDependiente,
        CancellationToken cancellationToken)
    {
        var cliente = await dbContext.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Identificacion == s.Identificacion, cancellationToken);

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == s.Id)
            .OrderBy(d => d.FechaCreacion)
            .ToListAsync(cancellationToken);

        var contenidos = new List<byte[]>();
        foreach (var d in documentos)
        {
            var contenido = await d.LeerContenidoAsync(almacenDocumentos, cancellationToken);
            if (contenido is not null)
                contenidos.Add(contenido);
        }

        return new BuscarUltimoEstadoSolicitudDatosDto
        {
            SolicitudId = s.Id,
            Solicitud = new BuscarSolicitudUnicaSinDocumentoSolicitudDto
            {
                Id = s.Id,
                EstadoId = s.Estado?.IdLegacy ?? 0,
                Estado = s.Estado is null ? null : new BuscarSolicitudUnicaSinDocumentoEstadoDto
                {
                    Id = s.Estado.IdLegacy ?? 0,
                    Descipcion = s.Estado.Descripcion
                },
                EntidadId = s.Entidad?.IdLegacy ?? 0,
                Entidad = s.Entidad is null ? null : new BuscarSolicitudUnicaSinDocumentoEntidadDto
                {
                    Id = s.Entidad.IdLegacy ?? 0,
                    Descipcion = s.Entidad.Descripcion,
                    Otp = s.Entidad.Otp,
                    TextoContenido = s.Entidad.TextoContenido,
                    TextoAceptacion = s.Entidad.TextoAceptacion,
                    TextoRechazo = s.Entidad.TextoRechazo,
                    TextoRecordatorio = s.Entidad.TextoRecordatorio,
                    TextoExpirado = s.Entidad.TextoExpirado,
                    MesesVigencia = s.Entidad.MesesVigencia,
                    Clase = s.Entidad.Clase,
                    SubClase = s.Entidad.SubClase,
                    TipoDocumento = s.Entidad.TipoDocumento,
                    SubirGestorDocumental = s.Entidad.SubirGestorDocumental,
                    TramaSubidaGestorDocumental = s.Entidad.TramaSubidaGestorDocumental,
                    TramaDescargaGestorDocumental = s.Entidad.TramaDescargaGestorDocumental,
                    TipoDocumentoEnvio = s.Entidad.TipoDocumentoEnvio,
                    PosicionFirma = s.Entidad.PosicionFirma
                },
                SubEntidadId = s.SubEntidad?.IdLegacy ?? 0,
                Codigo = s.Codigo,
                Identificacion = s.Identificacion,
                Celular = s.Celular,
                Email = s.Email,
                EmailNotificantes = s.EmailNotificantes,
                FechaIngreso = s.FechaIngreso,
                FechaVigencia = s.FechaVigencia,
                IngresoGestorDocumental = s.IngresoGestorDocumental,
                SignUuid = s.SignUuid,
                DocId = s.DocId,
                UrlFirma = s.UrlFirma,
                MotivoRechazo = s.MotivoRechazo,
                SolicitudValida = s.SolicitudValida,
                Usuario = s.Usuario,
                IdDependiente = incluirIdDependiente ? s.IdDependiente : Guid.Empty
            },
            Cliente = cliente is null ? null : new BuscarUltimoEstadoClienteDto
            {
                Id = cliente.Id,
                Identificacion = cliente.Identificacion,
                Nombres = cliente.Nombres,
                ApellidoPaterno = cliente.ApellidoPaterno,
                ApellidoMaterno = cliente.ApellidoMaterno,
                Provincia = cliente.Provincia,
                Ciudad = cliente.Ciudad,
                Direccion = cliente.Direccion,
                FechaCreacion = cliente.FechaCreacion
            },
            Documentos = contenidos.Select(Convert.ToBase64String).ToList(),
            DocumentoValidacion = contenidos.Count > 0 && EsPdf(contenidos[0])
        };
    }

    /// <summary>Adapta los datos disponibles al contrato legacy sin modificar la lectura de documentos.</summary>
    public static BuscarUltimoEstadoDatosLegacyDto ConstruirLegacy(BuscarUltimoEstadoSolicitudDatosDto datos, SolicitudEntidad solicitud)
    {
        var estado = solicitud.Estado;
        var entidad = solicitud.Entidad;
        var cliente = datos.Cliente;
        var origen = datos.Solicitud;
        return new BuscarUltimoEstadoDatosLegacyDto
        {
            SolicitudId = datos.SolicitudId,
            Documentos = datos.Documentos,
            DocumentoValidacion = datos.DocumentoValidacion,
            Cliente = cliente is null ? null : new BuscarUltimoEstadoClienteLegacyDto
            {
                Id = cliente.Id,
                Identificacion = cliente.Identificacion,
                Nombres = cliente.Nombres,
                ApellidoPaterno = cliente.ApellidoPaterno,
                ApellidoMaterno = cliente.ApellidoMaterno,
                Provincia = cliente.Provincia,
                Ciudad = cliente.Ciudad,
                Direccion = cliente.Direccion,
                Fecha = cliente.FechaCreacion
            },
            Solicitud = new BuscarUltimoEstadoSolicitudLegacyDto
            {
                Id = origen.Id,
                EstadoId = estado?.IdLegacy,
                Estado = estado is null ? null : new BuscarUltimoEstadoEstadoLegacyDto
                {
                    Id = estado.IdLegacy,
                    Descipcion = estado.Descripcion,
                    Estado = estado.Activo,
                    Fecha = estado.FechaCreacion
                },
                EntidadId = entidad?.IdLegacy,
                Entidad = entidad is null ? null : new BuscarUltimoEstadoEntidadLegacyDto
                {
                    Id = entidad.IdLegacy,
                    Descipcion = entidad.Descripcion,
                    Otp = entidad.Otp,
                    TextoContenido = entidad.TextoContenido,
                    TextoAceptacion = entidad.TextoAceptacion,
                    TextoRechazo = entidad.TextoRechazo,
                    TextoRecordatorio = entidad.TextoRecordatorio,
                    TextoExpirado = entidad.TextoExpirado,
                    MesesVigencia = entidad.MesesVigencia,
                    Clase = entidad.Clase,
                    SubClase = entidad.SubClase,
                    TipoDocumento = entidad.TipoDocumento,
                    SubirGestorDocumental = entidad.SubirGestorDocumental,
                    TramaSubidaGestorDocumental = entidad.TramaSubidaGestorDocumental,
                    TramaDescargaGestorDocumental = entidad.TramaDescargaGestorDocumental,
                    AplicacionId = entidad.Aplicacion?.IdLegacy,
                    TipoDocumentoEnvio = entidad.TipoDocumentoEnvio,
                    PosicionFirma = entidad.PosicionFirma,
                    Fecha = entidad.FechaCreacion
                },
                SubEntidadId = solicitud.SubEntidadId.HasValue ? solicitud.SubEntidad?.IdLegacy : 0,
                Usuario = origen.Usuario,
                IdDependiente = origen.IdDependiente,
                Codigo = origen.Codigo,
                Identificacion = origen.Identificacion,
                Celular = origen.Celular,
                Email = origen.Email,
                FechaIngreso = origen.FechaIngreso,
                FechaVigencia = origen.FechaVigencia,
                IngresoGestorDocumental = origen.IngresoGestorDocumental,
                SignUuid = origen.SignUuid,
                DocId = origen.DocId,
                UrlFirma = origen.UrlFirma,
                MotivoRechazo = origen.MotivoRechazo,
                SolicitudValida = origen.SolicitudValida,
                EmailNotificantes = origen.EmailNotificantes
            }
        };
    }
}
