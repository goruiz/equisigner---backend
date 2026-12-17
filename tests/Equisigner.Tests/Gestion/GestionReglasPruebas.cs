using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;
using Equisigner.Features.Gestion.Dominio;
using Equisigner.Features.Gestion.Entidades.ObtenerEntidadesPermitidasPorUsuario;
using Equisigner.Features.Gestion.Grupos;
using Equisigner.Features.Gestion.Grupos.ActualizarGrupo;
using Equisigner.Features.Gestion.Grupos.AgregarEntidadAGrupo;
using Equisigner.Features.Gestion.Grupos.AgregarUsuarioAGrupo;
using Equisigner.Features.Gestion.Grupos.CrearGrupo;
using Equisigner.Features.Gestion.Grupos.EliminarGrupo;
using Equisigner.Features.Gestion.Grupos.QuitarEntidadDeGrupo;
using Equisigner.Features.Gestion.Solicitudes.ConsultarSolicitudes;
using Equisigner.Features.Gestion.UsuariosEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using Equisigner.Tests.Infra;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Tests.Gestion;

/// <summary>Pruebas unitarias de los validadores y de las reglas de negocio de los casos de uso de Gestión (EF Core InMemory).</summary>
public sealed class GestionReglasPruebas
{
    private sealed class UsuarioFalso : IUsuarioActual
    {
        public Guid ObtenerId() => Guid.Parse("11111111-1111-1111-1111-111111111111");
        public string ObtenerEmail() => null;
    }

    private readonly FabricaInMemory fabrica = new(Guid.NewGuid().ToString());
    private readonly IUsuarioActual usuario = new UsuarioFalso();

    private async Task PrepararAsync()
    {
        await using var db = await fabrica.CrearDbContextEquisignerAsync();
        await db.Database.EnsureCreatedAsync();
    }

    private CrearUsuarioEntidadManejador CrearUsuario() => new(fabrica, new CrearUsuarioEntidadValidador(), usuario);
    private ActualizarUsuarioEntidadManejador ActualizarUsuario() => new(fabrica, new ActualizarUsuarioEntidadValidador(), usuario);
    private CrearGrupoManejador CrearGrupo() => new(fabrica, new CrearGrupoValidador(), usuario);

    private static CrearUsuarioEntidadSolicitudDto Nuevo(string email = "ana@ejemplo.test", int permiso = 1) => new()
    {
        Nombres = "Ana", Apellidos = "Paz", Email = email, PermisoVisualizacionId = permiso, EstaActivo = true
    };

    // ---------- Validadores ----------

    [Theory]
    [InlineData("", "Paz", "a@b.test", 1)]
    [InlineData("Ana", "", "a@b.test", 1)]
    [InlineData("Ana", "Paz", "", 1)]
    [InlineData("Ana", "Paz", "no-es-correo", 1)]
    [InlineData("Ana", "Paz", "a@b.test", 0)]
    public void ValidadorCrearUsuario_RechazaDatosInvalidos(string nombres, string apellidos, string email, int permiso)
    {
        var resultado = new CrearUsuarioEntidadValidador().Validate(new CrearUsuarioEntidadSolicitudDto
        {
            Nombres = nombres, Apellidos = apellidos, Email = email, PermisoVisualizacionId = permiso
        });

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void ValidadorCrearUsuario_RechazaLongitudesExcesivasYAceptaDatosValidos()
    {
        var validador = new CrearUsuarioEntidadValidador();

        Assert.True(validador.Validate(Nuevo()).IsValid);
        Assert.False(validador.Validate(new CrearUsuarioEntidadSolicitudDto
        {
            Nombres = new string('a', 201), Apellidos = "Paz", Email = "a@b.test", PermisoVisualizacionId = 1
        }).IsValid);
    }

    [Fact]
    public void ValidadorActualizarUsuario_IgnoraCamposAusentesYExigeIdYValoresNoVacios()
    {
        var validador = new ActualizarUsuarioEntidadValidador();

        Assert.True(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 3 }).IsValid);
        Assert.True(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 3, EstaActivo = false }).IsValid);
        Assert.False(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 0, Nombres = "X" }).IsValid);
        Assert.False(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 3, Nombres = "  " }).IsValid);
        Assert.False(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 3, Email = "malo" }).IsValid);
        Assert.False(validador.Validate(new ActualizarUsuarioEntidadSolicitudDto { Id = 3, PermisoVisualizacionId = 0 }).IsValid);
    }

    [Fact]
    public void ValidadoresDeGrupoYAsignaciones()
    {
        Assert.True(new CrearGrupoValidador().Validate(new CrearGrupoSolicitudDto { NombreGrupo = "G" }).IsValid);
        Assert.False(new CrearGrupoValidador().Validate(new CrearGrupoSolicitudDto { NombreGrupo = " " }).IsValid);
        Assert.False(new CrearGrupoValidador().Validate(new CrearGrupoSolicitudDto { NombreGrupo = new string('g', 201) }).IsValid);

        Assert.False(new ActualizarGrupoValidador().Validate(new ActualizarGrupoSolicitudDto { Id = 0, NombreGrupo = "G" }).IsValid);
        Assert.True(new ActualizarGrupoValidador().Validate(new ActualizarGrupoSolicitudDto { Id = 1, NombreGrupo = "G" }).IsValid);

        Assert.True(new GrupoEntidadValidador().Validate(new GrupoEntidadSolicitudDto { GrupoId = 1, EntidadId = 2 }).IsValid);
        Assert.False(new GrupoEntidadValidador().Validate(new GrupoEntidadSolicitudDto { GrupoId = 0, EntidadId = 2 }).IsValid);
        Assert.False(new GrupoUsuarioValidador().Validate(new GrupoUsuarioSolicitudDto { GrupoId = 1, EntidadUsuarioId = 0 }).IsValid);
    }

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(0, 0, true)]
    [InlineData(1, 200, true)]
    [InlineData(1, 201, false)]
    [InlineData(-1, 10, false)]
    [InlineData(1, -5, false)]
    public void ValidadorConsultarSolicitudes_LimitaPaginacion(int pagina, int tamano, bool valido) =>
        Assert.Equal(valido, new ConsultarSolicitudesValidador().Validate(new ConsultarSolicitudesSolicitudDto { Pagina = pagina, TamanoPagina = tamano }).IsValid);

    [Fact]
    public void ValidadorConsultarSolicitudes_ExigeRangoDeFechasCoherente()
    {
        var validador = new ConsultarSolicitudesValidador();
        var inicio = new DateTime(2026, 3, 10, 5, 0, 0, DateTimeKind.Utc);

        Assert.True(validador.Validate(new ConsultarSolicitudesSolicitudDto { FechaInicio = inicio, FechaFin = inicio }).IsValid);
        Assert.False(validador.Validate(new ConsultarSolicitudesSolicitudDto { FechaInicio = inicio, FechaFin = inicio.AddDays(-1) }).IsValid);
    }

    [Fact]
    public void ConsultarSolicitudes_ConvierteFechasUtcAHoraDeEcuadorEIncluyeElDiaFinal()
    {
        var inicio = ConsultarSolicitudesManejador.ConvertirInicio(new DateTime(2026, 3, 2, 5, 0, 0, DateTimeKind.Utc));
        var fin = ConsultarSolicitudesManejador.ConvertirFin(new DateTime(2026, 3, 3, 5, 0, 0, DateTimeKind.Utc));
        var finConHora = ConsultarSolicitudesManejador.ConvertirFin(new DateTime(2026, 3, 3, 15, 30, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 3, 2, 0, 0, 0), inicio);
        Assert.Equal(new DateTime(2026, 3, 3, 23, 59, 59).AddTicks(9_999_999), fin);
        Assert.Equal(new DateTime(2026, 3, 3, 10, 30, 0), finConHora);
        Assert.Null(ConsultarSolicitudesManejador.ConvertirInicio(null));
        Assert.Null(ConsultarSolicitudesManejador.ConvertirFin(null));
    }

    // ---------- Usuarios ----------

    [Fact]
    public async Task CrearUsuario_RechazaCorreoDuplicadoSinDistinguirMayusculasYLiberaloAlEliminar()
    {
        await PrepararAsync();
        var creado = await CrearUsuario().EjecutarAsync(Nuevo("Ana@Ejemplo.test"));
        Assert.Equal("Administrador", (await CrearUsuario().EjecutarAsync(Nuevo("otra@ejemplo.test", permiso: 2))).PermisoVisualizacion.Descripcion);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearUsuario().EjecutarAsync(Nuevo("ana@ejemplo.TEST")));
        Assert.Contains("correo", ex.Message);

        await new Equisigner.Features.Gestion.UsuariosEntidad.EliminarUsuarioEntidad.EliminarUsuarioEntidadManejador(fabrica, usuario).EjecutarAsync(creado.Id);
        await CrearUsuario().EjecutarAsync(Nuevo("ana@ejemplo.test"));
    }

    [Fact]
    public async Task CrearUsuario_ExigePermisoExistenteYRegistraAuditoria()
    {
        await PrepararAsync();

        await Assert.ThrowsAsync<ReglaNegocioException>(() => CrearUsuario().EjecutarAsync(Nuevo(permiso: 99)));
        await Assert.ThrowsAsync<ValidacionAppException>(() => CrearUsuario().EjecutarAsync(Nuevo("malo")));

        var creado = await CrearUsuario().EjecutarAsync(Nuevo());
        await using var db = await fabrica.CrearDbContextEquisignerAsync();
        var entidad = await db.UsuariosEntidad.SingleAsync(u => u.Id == creado.Id);
        Assert.Equal(usuario.ObtenerId(), entidad.CreadoPor);
        Assert.True(entidad.FechaCreacion > DateTime.MinValue);
        Assert.False(entidad.EsEliminado);
    }

    [Fact]
    public async Task ActualizarUsuario_EsParcialYMantieneElCorreoUnico()
    {
        await PrepararAsync();
        var a = await CrearUsuario().EjecutarAsync(Nuevo("a@ejemplo.test"));
        await CrearUsuario().EjecutarAsync(Nuevo("b@ejemplo.test"));

        var resultado = await ActualizarUsuario().EjecutarAsync(new ActualizarUsuarioEntidadSolicitudDto { Id = a.Id, Nombres = "Nuevo", EstaActivo = false });
        Assert.Equal("Nuevo", resultado.Nombres);
        Assert.Equal("Paz", resultado.Apellidos);
        Assert.Equal("a@ejemplo.test", resultado.Email);
        Assert.False(resultado.EstaActivo);

        // Reenviar el mismo correo propio es válido; el de otro usuario no.
        await ActualizarUsuario().EjecutarAsync(new ActualizarUsuarioEntidadSolicitudDto { Id = a.Id, Email = "A@ejemplo.test" });
        await Assert.ThrowsAsync<ReglaNegocioException>(() => ActualizarUsuario().EjecutarAsync(new ActualizarUsuarioEntidadSolicitudDto { Id = a.Id, Email = "b@ejemplo.test" }));
        await Assert.ThrowsAsync<NotFoundAppException>(() => ActualizarUsuario().EjecutarAsync(new ActualizarUsuarioEntidadSolicitudDto { Id = 999, Nombres = "x" }));
    }

    // ---------- Grupos y asignaciones ----------

    private sealed record Escenario(int GrupoId, int UsuarioId, int OtroUsuarioId, Guid EntidadA, Guid EntidadB);

    private async Task<Escenario> EscenarioAsync()
    {
        await PrepararAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "App" };
        var a = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, IdLegacy = 10, Descripcion = "A" };
        var b = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, IdLegacy = 20, Descripcion = "B" };
        var sinIdPublico = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Descripcion = "Sin id" };
        await using (var db = await fabrica.CrearDbContextEquisignerAsync())
        {
            db.Aplicaciones.Add(aplicacion);
            db.EntidadesFirma.AddRange(a, b, sinIdPublico);
            await db.SaveChangesAsync();
        }

        var grupo = await CrearGrupo().EjecutarAsync(new CrearGrupoSolicitudDto { NombreGrupo = "  Corredores  " });
        var u1 = await CrearUsuario().EjecutarAsync(Nuevo("u1@ejemplo.test"));
        var u2 = await CrearUsuario().EjecutarAsync(Nuevo("u2@ejemplo.test"));
        return new Escenario(grupo.Id, u1.Id, u2.Id, a.Id, b.Id);
    }

    private AgregarEntidadAGrupoManejador AgregarEntidad() => new(fabrica, new GrupoEntidadValidador(), usuario);
    private QuitarEntidadDeGrupoManejador QuitarEntidad() => new(fabrica, new GrupoEntidadValidador(), usuario);
    private AgregarUsuarioAGrupoManejador AgregarUsuario() => new(fabrica, new GrupoUsuarioValidador(), usuario);
    private ObtenerEntidadesPermitidasPorUsuarioManejador Permitidas() => new(fabrica);

    [Fact]
    public async Task CrearGrupo_NacActivoYRecortaElNombre()
    {
        var e = await EscenarioAsync();
        await using var db = await fabrica.CrearDbContextEquisignerAsync();
        var grupo = await db.Grupos.SingleAsync(g => g.Id == e.GrupoId);

        Assert.Equal("Corredores", grupo.NombreGrupo);
        Assert.True(grupo.EstaActivo);
    }

    [Fact]
    public async Task AgregarEntidad_NoDuplicaReactivaYQuitarEsBajaLogica()
    {
        var e = await EscenarioAsync();
        var solicitud = new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 10 };

        await AgregarEntidad().EjecutarAsync(solicitud);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => AgregarEntidad().EjecutarAsync(solicitud));

        await QuitarEntidad().EjecutarAsync(solicitud);
        await QuitarEntidad().EjecutarAsync(solicitud); // idempotente

        await using (var db = await fabrica.CrearDbContextEquisignerAsync())
        {
            var fila = await db.GruposEntidad.SingleAsync();
            Assert.False(fila.ConexionActiva); // la fila se conserva
        }

        await AgregarEntidad().EjecutarAsync(solicitud); // reactiva sin duplicar
        await using (var db = await fabrica.CrearDbContextEquisignerAsync())
        {
            var fila = await db.GruposEntidad.SingleAsync();
            Assert.True(fila.ConexionActiva);
            Assert.NotNull(fila.FechaModificacion);
        }

        await Assert.ThrowsAsync<NotFoundAppException>(() => QuitarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 20 }));
        await Assert.ThrowsAsync<NotFoundAppException>(() => AgregarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 555 }));
        await Assert.ThrowsAsync<NotFoundAppException>(() => AgregarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = 555, EntidadId = 10 }));
        await Assert.ThrowsAsync<ValidacionAppException>(() => AgregarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = 0, EntidadId = 10 }));
    }

    [Fact]
    public async Task EntidadesPermitidas_SoloGruposActivosConAsignacionesActivas()
    {
        var e = await EscenarioAsync();
        await AgregarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 10 });
        await AgregarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 20 });
        await AgregarUsuario().EjecutarAsync(new GrupoUsuarioSolicitudDto { GrupoId = e.GrupoId, EntidadUsuarioId = e.UsuarioId });

        var porId = new EntidadesPermitidasSolicitudDto { UsuarioId = e.UsuarioId };
        Assert.Equal(new[] { e.EntidadA, e.EntidadB }.OrderBy(x => x), (await Permitidas().EjecutarAsync(porId)).OrderBy(x => x));

        // Id y correo deben corresponder al mismo usuario.
        Assert.Empty(await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto { UsuarioId = e.UsuarioId, Email = "u2@ejemplo.test" }));
        Assert.Equal(2, (await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto { Email = "U1@ejemplo.test" })).Count);

        // Sin asignación al grupo no ve nada; sin filtros no hay restricción.
        Assert.Empty(await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto { UsuarioId = e.OtroUsuarioId }));
        Assert.Null(await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto()));

        // Desactivar la entidad, la pertenencia del usuario o el grupo retira el acceso.
        await QuitarEntidad().EjecutarAsync(new GrupoEntidadSolicitudDto { GrupoId = e.GrupoId, EntidadId = 20 });
        Assert.Equal([e.EntidadA], await Permitidas().EjecutarAsync(porId));

        await new ActualizarGrupoManejador(fabrica, new ActualizarGrupoValidador(), usuario)
            .EjecutarAsync(new ActualizarGrupoSolicitudDto { Id = e.GrupoId, NombreGrupo = "Corredores", EstaActivo = false });
        Assert.Empty(await Permitidas().EjecutarAsync(porId));

        await new ActualizarGrupoManejador(fabrica, new ActualizarGrupoValidador(), usuario)
            .EjecutarAsync(new ActualizarGrupoSolicitudDto { Id = e.GrupoId, NombreGrupo = "Corredores", EstaActivo = true });
        Assert.Single(await Permitidas().EjecutarAsync(porId));

        await new EliminarGrupoManejador(fabrica, usuario).EjecutarAsync(e.GrupoId);
        Assert.Empty(await Permitidas().EjecutarAsync(porId));
    }

    [Fact]
    public async Task EntidadesPermitidas_UnAdministradorNoTieneRestriccion_UnUsuarioInactivoNoVeNada()
    {
        await PrepararAsync();
        var admin = await CrearUsuario().EjecutarAsync(Nuevo("admin@ejemplo.test", permiso: 2));
        var inactivo = await CrearUsuario().EjecutarAsync(Nuevo("off@ejemplo.test"));
        await ActualizarUsuario().EjecutarAsync(new ActualizarUsuarioEntidadSolicitudDto { Id = inactivo.Id, EstaActivo = false });

        Assert.Null(await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto { UsuarioId = admin.Id }));
        Assert.Empty(await Permitidas().EjecutarAsync(new EntidadesPermitidasSolicitudDto { UsuarioId = inactivo.Id }));
    }

    // ---------- Núcleo (paginación del manejador de Firmas) ----------

    [Fact]
    public async Task BuscarSolicitudesPaginado_PaginaEnBaseDeDatosYNoAlteraElContratoSinPaginar()
    {
        await PrepararAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "App" };
        var entidad = new EntidadFirmaEntidad { Id = Guid.NewGuid(), AplicacionId = aplicacion.Id, Descripcion = "E" };
        var estado = new Equisigner.Features.Firmas.Estado.EstadoEntidad { Id = Guid.NewGuid(), Descripcion = "Enviado" };
        await using (var db = await fabrica.CrearDbContextEquisignerAsync())
        {
            db.Aplicaciones.Add(aplicacion);
            db.EntidadesFirma.Add(entidad);
            db.Estados.Add(estado);
            for (var i = 1; i <= 7; i++)
            {
                db.Solicitudes.Add(new Equisigner.Features.Firmas.Solicitud.SolicitudEntidad
                {
                    Id = Guid.NewGuid(), IdDependiente = Guid.NewGuid(), EntidadId = entidad.Id, EstadoId = estado.Id,
                    Identificacion = $"id{i}", Celular = "1", Email = "e@e.test", SignUuid = "", DocId = "",
                    FechaIngreso = new DateTime(2026, 1, i), FechaVigencia = new DateTime(2027, 1, i)
                });
            }
            await db.SaveChangesAsync();
        }

        var manejador = new BuscarSolicitudesManejador(fabrica);
        var pagina2 = await manejador.EjecutarPaginadoAsync(new BuscarSolicitudesSolicitudDto(), 2, 3);
        Assert.Equal(7, pagina2.Total);
        Assert.Equal(2, pagina2.Pagina);
        Assert.Equal(["id4", "id3", "id2"], pagina2.Elementos.Select(e => e.Identificacion));

        var normalizada = await manejador.EjecutarPaginadoAsync(new BuscarSolicitudesSolicitudDto(), 0, 0);
        Assert.Equal(1, normalizada.Pagina);
        Assert.Equal(PaginacionExtensiones.TamanoPaginaPorDefecto, normalizada.TamanoPagina);
        Assert.Equal(7, normalizada.Elementos.Count);

        Assert.Empty((await manejador.EjecutarPaginadoAsync(new BuscarSolicitudesSolicitudDto { EntidadIdsPermitidas = [] }, 1, 10)).Elementos);
        Assert.Equal(7, (await manejador.EjecutarAsync(new BuscarSolicitudesSolicitudDto())).Count); // contrato anterior intacto
    }

    // ---------- Siembra de desarrollo ----------

    [Fact]
    public async Task SembradoDesarrollo_EsIdempotenteYCreaAdministradorCatalogosYSolicitudes()
    {
        await PrepararAsync();
        var directorio = Path.Combine(Path.GetTempPath(), "equisigner-siembra-" + Guid.NewGuid().ToString("N"));
        try
        {
            var almacen = new AlmacenDocumentosCarpetaCompartida(Microsoft.Extensions.Options.Options.Create(new AlmacenDocumentosOpciones { RutaRaiz = directorio }));

            for (var i = 0; i < 2; i++)
            {
                await using var db = await fabrica.CrearDbContextEquisignerAsync();
                await SembradoDesarrollo.SembrarAsync(db, almacen, "admin@equisigner.example");
            }

            await using var verificacion = await fabrica.CrearDbContextEquisignerAsync();
            var admin = await verificacion.UsuariosEntidad.Include(u => u.PermisoVisualizacion).SingleAsync();
            Assert.Equal("admin@equisigner.example", admin.Email);
            Assert.Equal("Administrador", admin.PermisoVisualizacion.Descripcion);
            Assert.Equal(2, await verificacion.PermisosVisualizacion.CountAsync());
            Assert.Equal(12, await verificacion.Solicitudes.CountAsync());
            Assert.Equal(12, await verificacion.Documentos.CountAsync());
            Assert.Equal(3, await verificacion.EntidadesFirma.CountAsync());
            Assert.Contains(await verificacion.Estados.Select(e => e.IdLegacy).ToListAsync(), id => id == ConstantesLegacy.Estados.Firmado);
        }
        finally
        {
            if (Directory.Exists(directorio)) Directory.Delete(directorio, true);
        }
    }

    [Fact]
    public void PdfMinimo_EsUnPdfConEstructuraValida()
    {
        var texto = System.Text.Encoding.ASCII.GetString(SembradoDesarrollo.PdfMinimo("Hola (mundo)"));

        Assert.StartsWith("%PDF-1.4", texto);
        Assert.Contains("startxref", texto);
        Assert.EndsWith("%%EOF\n", texto);
        Assert.Contains("Hola \\(mundo\\)", texto);
    }
}
