using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Features.Gestion.Dominio;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Equisigner.Infrastructure.Persistence.Desarrollo;

/// <summary>Opciones del arranque de desarrollo (sección <c>Desarrollo</c>). Solo se leen en el entorno <c>Development</c>.</summary>
public sealed class DesarrolloOpciones
{
    public const string Seccion = "Desarrollo";

    /// <summary>Aplica las migraciones pendientes al iniciar (solo proveedores relacionales).</summary>
    public bool AplicarMigraciones { get; set; }

    /// <summary>Siembra datos de ejemplo (usuario administrador, catálogos y solicitudes de muestra). Es idempotente.</summary>
    public bool Sembrar { get; set; }

    /// <summary>Correo del usuario administrador de desarrollo (el frontend lo usa por defecto).</summary>
    public string EmailAdministrador { get; set; } = "admin@equisigner.example";

    /// <summary>Siembra de credenciales, plantillas y entidades para probar la firma y el correo en local (ver <c>docs/PRUEBA_FIRMA_LOCAL.md</c>).</summary>
    public FirmaLocalOpciones FirmaLocal { get; set; } = new();
}

/// <summary>
/// Inicialización de la base de datos SOLO en <c>Development</c>: aplicación de migraciones y siembra idempotente de datos de ejemplo.
/// Nunca se ejecuta en otros entornos. Cada bloque comprueba antes de insertar, de modo que se puede reiniciar la API sin duplicar datos.
/// </summary>
public static class SembradoDesarrollo
{
    /// <summary>Ejecuta migraciones y siembra si el entorno es Development y las opciones lo indican.</summary>
    public static async Task InicializarDesarrolloAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            return;

        var opciones = app.Services.GetRequiredService<IOptions<DesarrolloOpciones>>().Value;
        if (!opciones.AplicarMigraciones && !opciones.Sembrar && !opciones.FirmaLocal.Habilitado)
            return;

        await using var ambito = app.Services.CreateAsyncScope();
        var fabrica = ambito.ServiceProvider.GetRequiredService<IFabricaContextoBaseDatos>();
        var almacen = ambito.ServiceProvider.GetRequiredService<IAlmacenDocumentos>();
        var logger = ambito.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SembradoDesarrollo");

        try
        {
            await using var db = await fabrica.CrearDbContextEquisignerAsync();

            if (opciones.AplicarMigraciones && db.Database.IsRelational())
            {
                logger.LogInformation("Aplicando migraciones de base de datos (Development)...");
                await db.Database.MigrateAsync();
            }

            if (opciones.Sembrar)
                await SembrarAsync(db, almacen, opciones.EmailAdministrador, logger);

            if (opciones.FirmaLocal.Habilitado)
                await SembradoFirmaLocal.SembrarAsync(db, opciones.FirmaLocal, logger);
        }
        catch (Exception ex)
        {
            // En desarrollo la API debe poder arrancar sin base de datos (p. ej. solo para revisar Swagger): se informa y se continúa.
            logger.LogError(ex, "No se pudo inicializar la base de datos de desarrollo (migraciones/siembra). La API continúa sin datos de ejemplo.");
        }
    }

    /// <summary>Siembra idempotente de datos de ejemplo. Expuesto para pruebas.</summary>
    public static async Task SembrarAsync(BddEquisignerContext db, IAlmacenDocumentos almacen, string emailAdministrador, ILogger logger = null)
    {
        await SembrarPermisosYAdministradorAsync(db, emailAdministrador);
        await SembrarCatalogosAsync(db);
        await SembrarSolicitudesAsync(db, almacen);
        logger?.LogInformation("Datos de desarrollo sembrados (administrador {Email}).", emailAdministrador);
    }

    private static async Task SembrarPermisosYAdministradorAsync(BddEquisignerContext db, string email)
    {
        // Los permisos del catálogo vienen de la migración (HasData); con proveedores sin migraciones se aseguran aquí.
        foreach (var (id, descripcion) in new[]
                 {
                     (ConstantesLegacy.PermisosDeVisualizacion.Normal, PermisoVisualizacion.DescripcionVisualizador),
                     (ConstantesLegacy.PermisosDeVisualizacion.Administrador, PermisoVisualizacion.DescripcionAdministrador)
                 })
        {
            if (!await db.PermisosVisualizacion.AnyAsync(p => p.Id == id))
                db.PermisosVisualizacion.Add(new PermisoVisualizacion { Id = id, Descripcion = descripcion });
        }
        await db.SaveChangesAsync();

        var normalizado = email.Trim().ToLowerInvariant();
        if (!await db.UsuariosEntidad.AnyAsync(u => !u.EsEliminado && u.Email.ToLower() == normalizado))
        {
            db.UsuariosEntidad.Add(new UsuarioEntidad
            {
                Nombres = "Administrador",
                Apellidos = "Desarrollo",
                Email = email.Trim(),
                PermisoVisualizacionId = ConstantesLegacy.PermisosDeVisualizacion.Administrador,
                EstaActivo = true,
                FechaCreacion = FechaEcuador.Ahora
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SembrarCatalogosAsync(BddEquisignerContext db)
    {
        await SembrarCatalogosBaseAsync(db);
        await SembrarEntidadesEjemploAsync(db);
    }

    /// <summary>Estados y tipos imprescindibles para crear, firmar y rechazar solicitudes. Idempotente.</summary>
    internal static async Task SembrarCatalogosBaseAsync(BddEquisignerContext db)
    {
        var ahora = FechaEcuador.Ahora;

        foreach (var (idLegacy, descripcion) in new (long, string)[]
                 {
                     (ConstantesLegacy.Estados.Guardado, "Guardado"),
                     (ConstantesLegacy.Estados.Cancelado, "Cancelado"),
                     (ConstantesLegacy.Estados.Rechazado, "Rechazado"),
                     (ConstantesLegacy.Estados.Firmado, "Firmado"),
                     (ConstantesLegacy.Estados.Enviado, "Enviado")
                 })
        {
            if (!await db.Estados.AnyAsync(e => e.IdLegacy == idLegacy))
                db.Estados.Add(new EstadoEntidad { Id = Guid.NewGuid(), IdLegacy = idLegacy, Descripcion = descripcion, FechaCreacion = ahora });
        }

        foreach (var (idLegacy, descripcion) in new (long, string)[]
                 {
                     (ConstantesLegacy.Tipo.Maestra, "Maestra"),
                     (ConstantesLegacy.Tipo.Normal, "Normal")
                 })
        {
            if (!await db.Tipos.AnyAsync(t => t.IdLegacy == idLegacy))
                db.Tipos.Add(new TipoEntidad { Id = Guid.NewGuid(), IdLegacy = idLegacy, Descripcion = descripcion, FechaCreacion = ahora });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SembrarEntidadesEjemploAsync(BddEquisignerContext db)
    {
        var ahora = FechaEcuador.Ahora;
        var aplicacion = await db.Aplicaciones.FirstOrDefaultAsync(a => a.Descripcion == "Aplicación de ejemplo");
        if (aplicacion is null)
        {
            aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "Aplicación de ejemplo", FechaCreacion = ahora };
            db.Aplicaciones.Add(aplicacion);
        }

        foreach (var (idLegacy, descripcion) in new (long, string)[]
                 {
                     (ConstantesLegacy.Entidad.FormularioClientes, "Formulario de clientes"),
                     (ConstantesLegacy.Entidad.Fianzas, "Fianzas"),
                     (ConstantesLegacy.Entidad.Poliza, "Póliza")
                 })
        {
            if (!await db.EntidadesFirma.AnyAsync(e => e.IdLegacy == idLegacy))
            {
                db.EntidadesFirma.Add(new EntidadFirmaEntidad
                {
                    Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, IdLegacy = idLegacy, Descripcion = descripcion,
                    MesesVigencia = 12, FechaCreacion = ahora
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SembrarSolicitudesAsync(BddEquisignerContext db, IAlmacenDocumentos almacen)
    {
        // Solo si no hay ninguna solicitud: no se mezclan datos de muestra con datos reales o migrados.
        if (await db.Solicitudes.AnyAsync())
            return;

        var estados = await db.Estados.Where(e => e.IdLegacy != null).ToDictionaryAsync(e => e.IdLegacy.Value);
        var entidades = await db.EntidadesFirma.Where(e => e.IdLegacy != null).OrderBy(e => e.IdLegacy).ToListAsync();
        var tipos = await db.Tipos.Where(t => t.IdLegacy != null).ToDictionaryAsync(t => t.IdLegacy.Value);
        if (estados.Count == 0 || entidades.Count == 0)
            return;

        var estadosCiclo = new[]
        {
            ConstantesLegacy.Estados.Enviado, ConstantesLegacy.Estados.Firmado,
            ConstantesLegacy.Estados.Rechazado, ConstantesLegacy.Estados.Guardado
        }.Where(estados.ContainsKey).ToArray();
        var ahora = FechaEcuador.Ahora;

        for (var i = 0; i < 12; i++)
        {
            var estado = estados[estadosCiclo[i % estadosCiclo.Length]];
            var entidad = entidades[i % entidades.Count];
            var fecha = ahora.Date.AddDays(-i).AddHours(9);
            var solicitud = new SolicitudEntidad
            {
                Id = Guid.NewGuid(),
                IdDependiente = Guid.NewGuid(),
                EstadoId = estado.Id,
                EntidadId = entidad.Id,
                TipoId = tipos.TryGetValue(ConstantesLegacy.Tipo.Normal, out var tipo) ? tipo.Id : null,
                Usuario = "demo",
                Codigo = $"SOL-DEMO-{i + 1:000}",
                Identificacion = $"09{i + 1:00}000000",
                Celular = "0990000000",
                Email = $"cliente{i + 1}@ejemplo.test",
                FechaIngreso = fecha,
                FechaVigencia = fecha.AddMonths(entidad.MesesVigencia),
                SignUuid = "",
                DocId = "",
                IngresoGestorDocumental = 0,
                SolicitudValida = 1
            };
            db.Solicitudes.Add(solicitud);
            db.SolicitudesDetalle.Add(new SolicitudDetalleEntidad
            {
                Id = Guid.NewGuid(), SolicitudId = solicitud.Id, EstadoId = estado.Id, IdDependiente = Guid.NewGuid(),
                Email = solicitud.Email, Orden = 1, FechaIngreso = fecha, FechaVigencia = solicitud.FechaVigencia, Usuario = "demo"
            });

            var documento = new DocumentoEntidad
            {
                Id = Guid.NewGuid(), SolicitudId = solicitud.Id, Nombre = $"{solicitud.Codigo}", Extension = ".pdf",
                Tipo = "application/pdf", Activo = true, FechaCreacion = fecha
            };
            await documento.GuardarContenidoAsync(almacen, solicitud.Id, PdfMinimo($"Solicitud {solicitud.Codigo}"));
            db.Documentos.Add(documento);
        }

        await db.SaveChangesAsync();
    }

    /// <summary>PDF mínimo válido de una página con el texto indicado (sin dependencias externas).</summary>
    public static byte[] PdfMinimo(string texto)
    {
        var seguro = texto.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        var flujo = $"BT /F1 18 Tf 72 720 Td ({seguro}) Tj ET";
        var objetos = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {flujo.Length} >>\nstream\n{flujo}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };

        var sb = new System.Text.StringBuilder("%PDF-1.4\n");
        var posiciones = new List<int>();
        for (var i = 0; i < objetos.Length; i++)
        {
            posiciones.Add(sb.Length);
            sb.Append($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }

        var xref = sb.Length;
        sb.Append($"xref\n0 {objetos.Length + 1}\n0000000000 65535 f \n");
        foreach (var p in posiciones)
            sb.Append($"{p:0000000000} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objetos.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return System.Text.Encoding.ASCII.GetBytes(sb.ToString());
    }
}
