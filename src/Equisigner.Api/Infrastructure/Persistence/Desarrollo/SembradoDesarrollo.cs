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

            // El simulador solo se lanza si el catálogo de credenciales apunta a localhost; con un Eclisoft real no hace falta.
            var destino = await RegistrarDiagnosticoEclisoftAsync(ambito.ServiceProvider, logger);
            if (destino is not null && destino.StartsWith("SIMULADOR LOCAL", StringComparison.Ordinal))
                SimuladorEclisoftLocal.IniciarSiCorresponde(app, opciones.FirmaLocal, logger);
            else if (destino is not null)
                logger.LogInformation("Simulador de Eclisoft: no se inicia porque las credenciales apuntan a otro destino ({Destino}).", destino);
        }
        catch (Exception ex)
        {
            // En desarrollo la API debe poder arrancar sin base de datos (p. ej. solo para revisar Swagger): se informa y se continúa.
            logger.LogError(ex, "No se pudo inicializar la base de datos de desarrollo (migraciones/siembra). La API continúa sin datos de ejemplo.");
        }
    }

    /// <summary>Deja en el log si las credenciales de ECLISOFT están listas y a dónde apuntan (simulador o real), para detectar problemas al arrancar.</summary>
    private static async Task<string> RegistrarDiagnosticoEclisoftAsync(IServiceProvider proveedor, ILogger logger)
    {
        try
        {
            var diagnostico = await proveedor.GetRequiredService<Equisigner.Features.Firmas.Diagnostico.DiagnosticoEclisoftManejador>().EjecutarAsync(probar: false);
            if (diagnostico.Listo)
            {
                logger.LogInformation("Diagnóstico Eclisoft: credenciales completas. Destino: {Destino}. Para comprobar conexión y autenticación: GET /api/equisigner/diagnostico/eclisoft?probar=true", diagnostico.Destino);
                return diagnostico.Destino;
            }

            logger.LogWarning("Diagnóstico Eclisoft: la firma NO está lista. Destino: {Destino}. Problemas:{Problemas}", diagnostico.Destino,
                Environment.NewLine + string.Join(Environment.NewLine, diagnostico.Resumen.Select(r => "  - " + r)));
            return diagnostico.Destino;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo ejecutar el diagnóstico de Eclisoft al iniciar.");
            return null;
        }
    }

    /// <summary>Siembra idempotente de datos de ejemplo. Expuesto para pruebas.</summary>
    public static async Task SembrarAsync(BddEquisignerContext db, IAlmacenDocumentos almacen, string emailAdministrador, ILogger logger = null)
    {
        await SembrarPermisosYAdministradorAsync(db, emailAdministrador);
        await SembrarEntidadesEjemploAsync(db);
        await SembrarSolicitudesAsync(db, almacen);
        logger?.LogInformation("Datos de desarrollo sembrados (administrador {Email}).", emailAdministrador);
    }

    private static async Task SembrarPermisosYAdministradorAsync(BddEquisignerContext db, string email)
    {
        // Los permisos del catálogo vienen de la migración (HasData); con proveedores sin migraciones se aseguran aquí.
        foreach (var (id, descripcion) in new[]
                 {
                     (ConstantesNegocio.PermisosDeVisualizacion.Normal, PermisoVisualizacion.DescripcionVisualizador),
                     (ConstantesNegocio.PermisosDeVisualizacion.Administrador, PermisoVisualizacion.DescripcionAdministrador)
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
                PermisoVisualizacionId = ConstantesNegocio.PermisosDeVisualizacion.Administrador,
                EstaActivo = true,
                FechaCreacion = FechaEcuador.Ahora
            });
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Aplicación y entidades de ejemplo (solo desarrollo).</summary>
    private static async Task SembrarEntidadesEjemploAsync(BddEquisignerContext db)
    {
        var ahora = FechaEcuador.Ahora;
        var aplicacion = await db.Aplicaciones.FirstOrDefaultAsync(a => a.Descripcion == "Aplicación de ejemplo");
        if (aplicacion is null)
        {
            aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "Aplicación de ejemplo", FechaCreacion = ahora };
            db.Aplicaciones.Add(aplicacion);
        }

        foreach (var (codigo, descripcion) in new[]
                 {
                     (CodigosCatalogo.Entidades.FormularioClientes, "Formulario de clientes"),
                     (CodigosCatalogo.Entidades.Fianzas, "Fianzas"),
                     (CodigosCatalogo.Entidades.Poliza, "Póliza")
                 })
        {
            if (!await db.EntidadesFirma.AnyAsync(e => e.Codigo == codigo))
            {
                db.EntidadesFirma.Add(new EntidadFirmaEntidad
                {
                    Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Codigo = codigo, Descripcion = descripcion,
                    MesesVigencia = 12, FechaCreacion = ahora
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SembrarSolicitudesAsync(BddEquisignerContext db, IAlmacenDocumentos almacen)
    {
        // Solo si no hay ninguna solicitud: no se mezclan datos de muestra con datos reales.
        if (await db.Solicitudes.AnyAsync())
            return;

        var estados = await db.Estados.ToDictionaryAsync(e => e.Codigo);
        var entidades = await db.EntidadesFirma.Where(e => e.Codigo != null).OrderBy(e => e.Codigo).ToListAsync();
        var tipoNormalId = await db.ObtenerTipoIdAsync(CodigosCatalogo.Tipos.Normal);
        if (estados.Count == 0 || entidades.Count == 0)
            return;

        var estadosCiclo = new[]
        {
            CodigosCatalogo.Estados.Enviado, CodigosCatalogo.Estados.Firmado,
            CodigosCatalogo.Estados.Rechazado, CodigosCatalogo.Estados.Guardado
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
                TipoId = tipoNormalId,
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
