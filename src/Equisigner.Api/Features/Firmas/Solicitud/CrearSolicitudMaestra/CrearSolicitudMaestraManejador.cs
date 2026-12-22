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
/// Genera una solicitud "maestra" con estado "Guardado" y
/// TipoId = Maestra. A diferencia de la creacion estandar, la Identificacion se autogenera
/// (prefijo SOL-M- + parte del Id, max. 20 caracteres) y la solicitud queda auto-referenciada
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

        var entidad = await dbContext.EntidadesFirma.FirstOrDefaultAsync(e => e.Id == solicitud.EntidadId)
            ?? throw new NotFoundAppException("No se encontro la entidad de firma especificada.");

        var estadoGuardadoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Guardado);
        var tipoMaestraId = await dbContext.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.Maestra);

        var credencialFirmaSimple = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync("EQUISIGNERFIRMASIMPLE")
            ?? throw new NotFoundAppException("No se encontro la credencial 'EQUISIGNERFIRMASIMPLE'.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync();
        var rutasEscritas = new List<string>();

        try
        {
            var fechaIngreso = FechaEcuador.Ahora;
            var nuevoId = Guid.NewGuid();
            // 6 caracteres de prefijo + 14 del Guid = 20 (maximo de Identificacion); sin contar filas, para evitar colisiones concurrentes.
            var identificacionAutogenerada = $"{ConstantesNegocio.Parametros.PrefijoSolicitudMaestra}{nuevoId.ToString("N")[..14].ToUpperInvariant()}";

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
            foreach (var archivo in solicitud.Archivo)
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
                rutasEscritas.Add(await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.GuardarContenidoAsync(documento, almacenDocumentos, nuevaSolicitud.Id, archivo));
                dbContext.Documentos.Add(documento);
            }

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return CrearSolicitudRespuestaDto.Desde(nuevaSolicitud);
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            await Equisigner.Infrastructure.AlmacenDocumentos.DocumentoAlmacenExtensiones.EliminarSilenciosoAsync(almacenDocumentos, rutasEscritas);
            throw;
        }
    }
}
