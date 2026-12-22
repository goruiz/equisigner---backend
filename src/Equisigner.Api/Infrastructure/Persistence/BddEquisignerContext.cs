using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Certificado;
using Equisigner.Features.Firmas.Cliente;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Features.Firmas.Solicitud.Reintento;
using Equisigner.Features.Firmas.Solicitud.Reproceso;
using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Features.Firmas.UsuarioPortal;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.FirmaMasiva.Envios;
using Equisigner.Features.Gestion.Dominio;

namespace Equisigner.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core del producto Equisigner (firma electrónica). Todas las tablas se agrupan en el
/// esquema <c>Equisigner</c>. La cadena de conexión se resuelve en <see cref="FabricaContextoBaseDatos"/>.
/// </summary>
public partial class BddEquisignerContext : DbContext
{
    /// <summary>Constructor sin opciones; las pruebas derivan de la clase y configuran el proveedor en <c>OnConfiguring</c>.</summary>
    public BddEquisignerContext()
    {
    }

    public BddEquisignerContext(DbContextOptions<BddEquisignerContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AplicacionEntidad> Aplicaciones { get; set; }

    public virtual DbSet<CatalogoCredencialEntidad> CatalogoCredenciales { get; set; }

    public virtual DbSet<CertificadoEntidad> Certificados { get; set; }

    public virtual DbSet<ClienteEntidad> Clientes { get; set; }

    public virtual DbSet<EntidadFirmaEntidad> EntidadesFirma { get; set; }

    // FirmaMasiva
    public virtual DbSet<ConfiguracionFirmaMasivaEntidad> ConfiguracionesFirmaMasiva { get; set; }

    public virtual DbSet<LoteFirmaMasivaEntidad> LotesFirmaMasiva { get; set; }

    public virtual DbSet<LoteFirmaMasivaDetalleEntidad> LotesFirmaMasivaDetalle { get; set; }

    public virtual DbSet<EstadoEntidad> Estados { get; set; }

    public virtual DbSet<DocumentoEntidad> Documentos { get; set; }

    public virtual DbSet<IntentoFirmaEntidad> IntentosFirma { get; set; }

    public virtual DbSet<ReintentoEntidad> Reintentos { get; set; }

    public virtual DbSet<ReprocesoEntidad> Reprocesos { get; set; }

    public virtual DbSet<SolicitudDetalleEntidad> SolicitudesDetalle { get; set; }

    public virtual DbSet<SolicitudEntidad> Solicitudes { get; set; }

    public virtual DbSet<TipoEntidad> Tipos { get; set; }

    public virtual DbSet<WebhookEnvioEntidad> WebhooksEnvio { get; set; }

    public virtual DbSet<MenuEntidad> Menus { get; set; }

    public virtual DbSet<UsuarioPortalEntidad> UsuariosPortal { get; set; }

    public virtual DbSet<UsuarioPortalMenuEntidad> UsuariosPortalMenu { get; set; }

    // Gestión
    public virtual DbSet<PermisoVisualizacion> PermisosVisualizacion { get; set; }

    public virtual DbSet<UsuarioEntidad> UsuariosEntidad { get; set; }

    public virtual DbSet<Grupo> Grupos { get; set; }

    public virtual DbSet<GrupoEntidad> GruposEntidad { get; set; }

    public virtual DbSet<GrupoUsuarioEntidad> GruposUsuarioEntidad { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Equisigner");

        modelBuilder.Entity<EntidadFirmaEntidad>(b =>
        {
            b.HasOne(e => e.Aplicacion)
                .WithMany()
                .HasForeignKey(e => e.AplicacionId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });

        modelBuilder.Entity<DocumentoEntidad>(b =>
        {
            b.HasOne(e => e.Solicitud)
                .WithMany()
                .HasForeignKey(e => e.SolicitudId);

            b.HasOne(e => e.SolicitudDetalle)
                .WithMany()
                .HasForeignKey(e => e.SolicitudDetalleId);
        });

        modelBuilder.Entity<ReintentoEntidad>(b =>
        {
            b.HasOne(e => e.Solicitud)
                .WithMany()
                .HasForeignKey(e => e.SolicitudId);

            b.HasOne(e => e.SolicitudDetalle)
                .WithMany()
                .HasForeignKey(e => e.SolicitudDetalleId);
        });

        modelBuilder.Entity<ReprocesoEntidad>(b =>
        {
            b.HasOne(e => e.Entidad)
                .WithMany()
                .HasForeignKey(e => e.EntidadId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.HasOne(e => e.Estado)
                .WithMany()
                .HasForeignKey(e => e.EstadoId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });

        modelBuilder.Entity<SolicitudDetalleEntidad>(b =>
        {
            b.HasOne(e => e.Estado)
                .WithMany()
                .HasForeignKey(e => e.EstadoId);

            b.HasOne(e => e.Solicitud)
                .WithMany()
                .HasForeignKey(e => e.SolicitudId);
        });

        modelBuilder.Entity<SolicitudEntidad>(b =>
        {
            b.HasOne(e => e.Entidad)
                .WithMany()
                .HasForeignKey(e => e.EntidadId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.HasOne(e => e.Estado)
                .WithMany()
                .HasForeignKey(e => e.EstadoId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.HasOne(e => e.SubEntidad)
                .WithMany()
                .HasForeignKey(e => e.SubEntidadId);

            b.HasOne(e => e.Tipo)
                .WithMany()
                .HasForeignKey(e => e.TipoId);
        });

        modelBuilder.Entity<UsuarioPortalMenuEntidad>(b =>
        {
            b.HasOne(e => e.UsuarioPortal)
                .WithMany()
                .HasForeignKey(e => e.UsuarioPortalId);

            b.HasOne(e => e.Menu)
                .WithMany()
                .HasForeignKey(e => e.MenuId);
        });

        // FirmaMasiva
        modelBuilder.Entity<ConfiguracionFirmaMasivaEntidad>(b =>
        {
            b.HasOne(e => e.Entidad)
                .WithMany()
                .HasForeignKey(e => e.EntidadId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.HasIndex(e => e.EntidadId)
                .IsUnique()
                .HasDatabaseName("UX_ConfiguracionFirmaMasiva_EntidadId")
                .HasFilter("[EsEliminado] = 0");

            b.ToTable(t => t.HasCheckConstraint(
                "CK_ConfiguracionFirmaMasiva_RutaSalida",
                "[GuardarFirmadosEnSalida] = 0 OR ([RutaSalida] IS NOT NULL AND LTRIM(RTRIM([RutaSalida])) <> '')"));
        });

        modelBuilder.Entity<LoteFirmaMasivaEntidad>(b =>
        {
            b.HasOne(e => e.Entidad)
                .WithMany()
                .HasForeignKey(e => e.EntidadId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.HasMany(e => e.Detalles)
                .WithOne(d => d.Lote)
                .HasForeignKey(d => d.LoteId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.Property(e => e.Estado)
                .HasConversion<string>()
                .HasMaxLength(30);

            b.HasIndex(e => e.ClaveIdempotencia)
                .IsUnique()
                .HasDatabaseName(LoteFirmaMasivaEntidad.IndiceClaveIdempotencia);

            // Un solo lote en proceso por entidad, garantizado en la base.
            b.HasIndex(e => e.EntidadId)
                .IsUnique()
                .HasDatabaseName(LoteFirmaMasivaEntidad.IndiceEntidadEnProceso)
                .HasFilter("[EnProceso] = 1 AND [EsEliminado] = 0");
        });

        modelBuilder.Entity<LoteFirmaMasivaDetalleEntidad>(b =>
        {
            b.Property(e => e.Estado)
                .HasConversion<string>()
                .HasMaxLength(20);

            b.HasIndex(e => new { e.LoteId, e.FilaExcel })
                .IsUnique()
                .HasDatabaseName("UX_LoteFirmaMasivaDetalle_LoteFila");

            b.HasIndex(e => e.SolicitudId)
                .HasDatabaseName("IX_LoteFirmaMasivaDetalle_SolicitudId");
        });

        // Catálogos imprescindibles para operar: forman parte de la migración inicial (ids fijos, idempotente).
        var fechaSiembra = new DateTime(2026, 1, 1);
        modelBuilder.Entity<EstadoEntidad>().HasData(CodigosCatalogo.Estados.Todos.Select(e => new EstadoEntidad
            { Id = e.Id, Codigo = e.Codigo, Descripcion = e.Descripcion, Activo = true, FechaCreacion = fechaSiembra }));
        modelBuilder.Entity<TipoEntidad>().HasData(CodigosCatalogo.Tipos.Todos.Select(t => new TipoEntidad
            { Id = t.Id, Codigo = t.Codigo, Descripcion = t.Descripcion, Activo = true, FechaCreacion = fechaSiembra }));

        // Gestión
        modelBuilder.Entity<PermisoVisualizacion>(b =>
        {
            // Siembra idempotente: forma parte de la migración (InsertData) y del modelo; no se duplica al reaplicar.
            b.HasData(
                new PermisoVisualizacion { Id = ConstantesNegocio.PermisosDeVisualizacion.Normal, Descripcion = PermisoVisualizacion.DescripcionVisualizador },
                new PermisoVisualizacion { Id = ConstantesNegocio.PermisosDeVisualizacion.Administrador, Descripcion = PermisoVisualizacion.DescripcionAdministrador });
        });

        modelBuilder.Entity<UsuarioEntidad>(b =>
        {
            b.HasOne(e => e.PermisoVisualizacion)
                .WithMany()
                .HasForeignKey(e => e.PermisoVisualizacionId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // El correo es único entre los usuarios no eliminados.
            b.HasIndex(e => e.Email)
                .IsUnique()
                .HasDatabaseName("UX_UsuarioEntidad_Email")
                .HasFilter("[EsEliminado] = 0");
        });

        modelBuilder.Entity<GrupoEntidad>(b =>
        {
            b.HasOne(e => e.Grupo).WithMany().HasForeignKey(e => e.GrupoId).OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne(e => e.Entidad).WithMany().HasForeignKey(e => e.EntidadId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });

        modelBuilder.Entity<GrupoUsuarioEntidad>(b =>
        {
            b.HasOne(e => e.Grupo).WithMany().HasForeignKey(e => e.GrupoId).OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne(e => e.UsuarioEntidad).WithMany().HasForeignKey(e => e.UsuarioEntidadId).OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }
}
