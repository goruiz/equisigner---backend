using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>
/// Equivalente al legacy <c>Solicitud.GenerarMaestra(ViewModels.GenerarFirma)</c>
/// (Modelos/Solicitud.cs): genera una solicitud "maestra" con estado "Guardado" y
/// TipoId = Maestra. A diferencia de la creacion estandar, la Identificacion se autogenera
/// (prefijo SOL-M- + conteo, max. 20 caracteres) y la solicitud queda auto-referenciada
/// (IdDependiente = Id propio).
/// </summary>
public class CrearSolicitudMaestraManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearSolicitudMaestraSolicitudDto> validador,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    Equisigner.Infrastructure.AlmacenDocumentos.IAlmacenDocumentos almacenDocumentos)
{
    public async Task<CrearSolicitudRespuestaDto> EjecutarAsync(CrearSolicitudMaestraSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidad = (solicitud.EntidadGuid.HasValue
                ? await dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.Id == solicitud.EntidadGuid.Value)
                : await dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.IdLegacy == solicitud.EntidadId))
            ?? throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        var estadoGuardadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Guardado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (estadoGuardadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Guardado' no encontrado en la correlacion de estados.");

        var tipoMaestraId = await dbContext.Tipos
            .Where(t => t.IdLegacy == ConstantesLegacy.Tipo.Maestra)
            .Select(t => t.Id)
            .FirstOrDefaultAsync();

        if (tipoMaestraId == Guid.Empty)
            throw new NotFoundAppException("Tipo 'Maestra' no encontrado en la correlacion de tipos.");

        var credencialFirmaSimple = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync("EQUISIGNERFIRMASIMPLE")
            ?? throw new NotFoundAppException("No se encontro la credencial 'EQUISIGNERFIRMASIMPLE'.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync();
        var rutasEscritas = new List<string>();

        try
        {
            var fechaIngreso = FechaEcuador.Ahora;
            var nuevoId = Guid.NewGuid();
            var totalSolicitudes = await dbContext.Solicitudes.CountAsync();
            var identificacionAutogenerada = $"{ConstantesLegacy.Parametros.Solicitud}{totalSolicitudes + 1}";

            var nuevaSolicitud = new SolicitudEntidad
            {
                Id = nuevoId,
                EstadoId = estadoGuardadoId,
                EntidadId = entidad.Id,
                TipoId = tipoMaestraId,
                Usuario = solicitud.Usuario,
                IdDependiente = nuevoId,
                Codigo = solicitud.Codigo,
                Identificacion = identificacionAutogenerada,
                Celular = solicitud.Celular,
                Email = solicitud.Email,
                EmailNotificantes = solicitud.EmailNotificantes,
                FechaIngreso = fechaIngreso,
                FechaVigencia = fechaIngreso.AddMonths(entidad.MesesVigencia),
                SignUuid = string.Empty,
                DocId = string.Empty,
                UrlFirma = (credencialFirmaSimple.Url ?? string.Empty) + nuevoId,
                IngresoGestorDocumental = 0,
                MotivoRechazo = string.Empty,
                SolicitudValida = 0
            };

            dbContext.Solicitudes.Add(nuevaSolicitud);

            var fecha = fechaIngreso.ToString("yyyyMMddhhmmss");
            var contador = 0;
            foreach (var archivo in solicitud.Archivos)
            {
                contador++;
                var documento = new DocumentoEntidad
                {
                    Id = Guid.NewGuid(),
                    SolicitudId = nuevaSolicitud.Id,
                    Nombre = $"{nuevaSolicitud.Identificacion} - {entidad.Descripcion.ToUpperInvariant()} - {fecha}{contador}",
                    Extension = ".pdf",
                    Tipo = "application/pdf",
                    FechaCreacion = fechaIngreso
                };
                rutasEscritas.Add(await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.GuardarContenidoAsync(documento, almacenDocumentos, nuevaSolicitud.Id, archivo.Base64));
                dbContext.Documentos.Add(documento);
            }

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new CrearSolicitudRespuestaDto
            {
                Id = nuevaSolicitud.Id,
                EstadoId = nuevaSolicitud.EstadoId,
                EntidadId = nuevaSolicitud.EntidadId,
                SubEntidadId = nuevaSolicitud.SubEntidadId,
                TipoId = nuevaSolicitud.TipoId,
                Usuario = nuevaSolicitud.Usuario,
                IdDependiente = nuevaSolicitud.IdDependiente,
                Codigo = nuevaSolicitud.Codigo,
                Identificacion = nuevaSolicitud.Identificacion,
                Celular = nuevaSolicitud.Celular,
                Email = nuevaSolicitud.Email,
                FechaIngreso = nuevaSolicitud.FechaIngreso,
                FechaVigencia = nuevaSolicitud.FechaVigencia,
                IngresoGestorDocumental = nuevaSolicitud.IngresoGestorDocumental,
                DescripcionIngresoGestorDocumental = nuevaSolicitud.DescripcionIngresoGestorDocumental,
                SignUuid = nuevaSolicitud.SignUuid,
                DocId = nuevaSolicitud.DocId,
                UrlFirma = nuevaSolicitud.UrlFirma,
                MotivoRechazo = nuevaSolicitud.MotivoRechazo,
                SolicitudValida = nuevaSolicitud.SolicitudValida,
                EmailNotificantes = nuevaSolicitud.EmailNotificantes,
                Pagina = nuevaSolicitud.Pagina,
                FirmarP12 = nuevaSolicitud.FirmarP12,
                FirmanteFirmarP12 = nuevaSolicitud.FirmanteFirmarP12
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.EliminarSilenciosoAsync(almacenDocumentos, rutasEscritas);
            throw;
        }
    }
}
