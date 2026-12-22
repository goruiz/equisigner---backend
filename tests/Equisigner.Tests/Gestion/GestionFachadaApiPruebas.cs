using Equisigner.Core.Utilitarios;
using System.Net;
using System.Text;
using System.Text.Json;
using Equisigner.Features.Firmas.Aplicacion;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Features.Firmas.Tipo;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence.Desarrollo;
using Equisigner.Tests.Infra;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Tests.Gestion;

/// <summary>
/// Integración de la fachada <c>/Gestion/*</c> sobre el servidor completo (EF Core InMemory): verbo, ruta, envoltura y forma JSON
/// exactos del contrato del frontend (camelCase, Grupo/GetById anidado, Documento/Descargar sin envoltura).
/// </summary>
public sealed class GestionFachadaApiPruebas : IDisposable
{
    private readonly EquisignerApiFactory fabrica = new();
    private readonly HttpClient cliente;
    private readonly Guid entidadUno = Guid.NewGuid(), entidadDos = Guid.NewGuid();
    private readonly Guid estadoFirmado = IdEstado(CodigosCatalogo.Estados.Firmado), estadoEnviado = IdEstado(CodigosCatalogo.Estados.Enviado), tipoNormal = CodigosCatalogo.Tipos.Todos.Single(t => t.Codigo == CodigosCatalogo.Tipos.Normal).Id;

    private static Guid IdEstado(string codigo) => CodigosCatalogo.Estados.Todos.Single(e => e.Codigo == codigo).Id;

    public GestionFachadaApiPruebas() => cliente = fabrica.CreateClient();

    public void Dispose()
    {
        cliente.Dispose();
        fabrica.Dispose();
    }

    // ---------- Utilidades ----------

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static void Propiedades(JsonElement elemento, params string[] esperadas) =>
        Assert.Equal(esperadas.OrderBy(x => x, StringComparer.Ordinal), elemento.EnumerateObject().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal));

    /// <summary>Valida la envoltura estándar y devuelve <c>datos</c>.</summary>
    private static JsonElement Envoltura(JsonElement raiz, int codigo = 200)
    {
        Propiedades(raiz, "datos", "codigo", "mensaje");
        Assert.Equal(codigo, raiz.GetProperty("codigo").GetInt32());
        Assert.Equal(JsonValueKind.String, raiz.GetProperty("mensaje").ValueKind);
        return raiz.GetProperty("datos");
    }

    private async Task<(HttpStatusCode Estado, JsonElement Cuerpo)> EnviarAsync(HttpMethod metodo, string ruta, string cuerpo = null)
    {
        using var peticion = new HttpRequestMessage(metodo, ruta);
        if (cuerpo is not null) peticion.Content = Json(cuerpo);
        using var respuesta = await cliente.SendAsync(peticion);
        var texto = await respuesta.Content.ReadAsStringAsync();
        var json = string.IsNullOrEmpty(texto) ? default : JsonSerializer.Deserialize<JsonElement>(texto);
        return (respuesta.StatusCode, json);
    }

    private async Task<JsonElement> OkAsync(HttpMethod metodo, string ruta, string cuerpo = null)
    {
        var (estado, json) = await EnviarAsync(metodo, ruta, cuerpo);
        Assert.Equal(HttpStatusCode.OK, estado);
        return json;
    }

    private async Task SembrarBaseAsync()
    {
        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        await db.Database.EnsureCreatedAsync(); // aplica la siembra HasData del catálogo de permisos
    }

    private async Task<List<Guid>> SembrarSolicitudesAsync()
    {
        await SembrarBaseAsync();
        var aplicacion = new AplicacionEntidad { Id = Guid.NewGuid(), Descripcion = "App" };
        var uno = new EntidadFirmaEntidad { Id = entidadUno, AplicacionId = aplicacion.Id, Codigo = "ENT_UNO", Descripcion = "Entidad Uno" };
        var dos = new EntidadFirmaEntidad { Id = entidadDos, AplicacionId = aplicacion.Id, Codigo = "ENT_DOS", Descripcion = "Entidad Dos" };

        var solicitudes = new List<SolicitudEntidad>();
        for (var i = 1; i <= 5; i++)
        {
            solicitudes.Add(new SolicitudEntidad
            {
                Id = Guid.NewGuid(), IdDependiente = Guid.NewGuid(),
                EntidadId = i <= 3 ? uno.Id : dos.Id, EstadoId = i % 2 == 0 ? estadoFirmado : estadoEnviado,
                TipoId = i == 1 ? tipoNormal : null, Usuario = "u", Codigo = $"C{i}", Identificacion = $"09{i}0000000",
                Celular = "0999999999", Email = $"c{i}@ejemplo.test", FechaIngreso = new DateTime(2026, 3, i, 10, 0, 0),
                FechaVigencia = new DateTime(2027, 3, i), SignUuid = "uuid", DocId = "doc", IngresoGestorDocumental = 1, SolicitudValida = 1
            });
        }

        await using var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync();
        db.Aplicaciones.Add(aplicacion);
        db.EntidadesFirma.AddRange(uno, dos);
        db.Solicitudes.AddRange(solicitudes);
        db.SolicitudesDetalle.Add(new SolicitudDetalleEntidad
        {
            Id = Guid.NewGuid(), SolicitudId = solicitudes[0].Id, EstadoId = estadoEnviado, IdDependiente = Guid.NewGuid(), Email = "firmante@ejemplo.test", Orden = 1
        });
        var doc1 = new DocumentoEntidad
        {
            Id = Guid.NewGuid(), SolicitudId = solicitudes[0].Id, Nombre = "doc1", Extension = ".pdf", Tipo = "application/pdf",
            Activo = true, FechaCreacion = new DateTime(2026, 3, 1)
        };
        await doc1.GuardarContenidoAsync(fabrica.Almacen, solicitudes[0].Id, SembradoDesarrollo.PdfMinimo("uno"));
        db.Documentos.Add(doc1);
        var doc2 = new DocumentoEntidad
        {
            Id = Guid.NewGuid(), SolicitudId = solicitudes[0].Id, Nombre = "doc2", Extension = ".pdf", Tipo = "application/pdf",
            Activo = true, FechaCreacion = new DateTime(2026, 3, 2)
        };
        await doc2.GuardarContenidoAsync(fabrica.Almacen, solicitudes[0].Id, SembradoDesarrollo.PdfMinimo("dos"));
        db.Documentos.Add(doc2);
        await db.SaveChangesAsync();
        return solicitudes.Select(s => s.Id).ToList();
    }

    private async Task<int> CrearUsuarioAsync(string email, int permiso = 1, string nombres = "Ana")
    {
        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/Crear",
            $$"""{"nombres":"{{nombres}}","apellidos":"Paz","email":"{{email}}","permisoVisualizacionId":{{permiso}},"estaActivo":true}"""));
        var lista = await OkAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/GetByFilters", $$"""{"page":1,"pageSize":50,"email":"{{email}}"}""");
        return Envoltura(lista).GetProperty("data")[0].GetProperty("id").GetInt32();
    }

    private async Task<int> CrearGrupoAsync(string nombre)
    {
        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/Crear", $$"""{"nombreGrupo":"{{nombre}}"}"""));
        var lista = await OkAsync(HttpMethod.Post, "/Gestion/Grupo/GetByFilters", $$"""{"page":1,"pageSize":50,"nombreGrupo":"{{nombre}}"}""");
        return Envoltura(lista).GetProperty("data")[0].GetProperty("id").GetInt32();
    }

    // ---------- Solicitudes, catálogos y documentos ----------

    [Fact]
    public async Task SolicitudGetByFilters_DevuelveContratoPaginadoCompleto()
    {
        await SembrarSolicitudesAsync();

        var datos = Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", """{"page":1,"pageSize":2}"""));

        Propiedades(datos, "total", "page", "pageSize", "data");
        Assert.Equal(5, datos.GetProperty("total").GetInt32());
        Assert.Equal(1, datos.GetProperty("page").GetInt32());
        Assert.Equal(2, datos.GetProperty("pageSize").GetInt32());
        var data = datos.GetProperty("data");
        Assert.Equal(2, data.GetArrayLength());

        var item = data[0]; // la más reciente (2026-03-05)
        Propiedades(item, "solicitudId", "solicitud");
        var s = item.GetProperty("solicitud");
        Propiedades(s, "id", "codigo", "identificacion", "celular", "email", "usuario", "fechaIngreso", "fechaVigencia",
            "ingresoGestorDocumental", "signUuid", "docId", "urlFirma", "motivoRechazo", "solicitudValida",
            "estado", "entidad", "tipo", "detalles");
        Assert.Equal(item.GetProperty("solicitudId").GetString(), s.GetProperty("id").GetString());
        Assert.Equal("C5", s.GetProperty("codigo").GetString());
        Assert.Equal("2026-03-05T10:00:00", s.GetProperty("fechaIngreso").GetString());
        Assert.Equal(JsonValueKind.Number, s.GetProperty("ingresoGestorDocumental").ValueKind);
        Propiedades(s.GetProperty("estado"), "id", "descripcion");
        Propiedades(s.GetProperty("entidad"), "id", "descripcion");
        Assert.Equal("Entidad Dos", s.GetProperty("entidad").GetProperty("descripcion").GetString());
        Assert.Equal(JsonValueKind.Null, s.GetProperty("tipo").ValueKind);
        Assert.Equal(JsonValueKind.Array, s.GetProperty("detalles").ValueKind);

        var ultima = (await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", """{"page":3,"pageSize":2}"""))
            .GetProperty("datos").GetProperty("data");
        Assert.Equal(1, ultima.GetArrayLength());
        var conTipoYDetalle = ultima[0].GetProperty("solicitud");
        Propiedades(conTipoYDetalle.GetProperty("tipo"), "id", "descripcion");
        var detalle = Assert.Single(conTipoYDetalle.GetProperty("detalles").EnumerateArray());
        Propiedades(detalle, "id", "orden", "email", "estado");
        Assert.Equal(1, detalle.GetProperty("orden").GetInt32());
    }

    [Fact]
    public async Task SolicitudGetByFilters_AplicaFiltrosDelContrato()
    {
        var ids = await SembrarSolicitudesAsync();

        async Task<JsonElement> Consultar(string cuerpo) =>
            Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", cuerpo));

        Assert.Equal(2, (await Consultar($$"""{"page":1,"pageSize":10,"estadoId":"{{estadoFirmado}}"}""")).GetProperty("total").GetInt32());
        Assert.Equal(3, (await Consultar($$"""{"page":1,"pageSize":10,"entidadId":"{{entidadUno}}"}""")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Consultar($$"""{"page":1,"pageSize":10,"tipoId":"{{tipoNormal}}"}""")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await Consultar("""{"page":1,"pageSize":10,"identificacion":"0930000000"}""")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await Consultar($$"""{"page":1,"pageSize":10,"estadoId":"{{Guid.NewGuid()}}"}""")).GetProperty("total").GetInt32());

        var parte = ids[0].ToString()[..8].ToUpperInvariant();
        Assert.Equal(1, (await Consultar($$"""{"page":1,"pageSize":10,"solicitudId":"{{parte}}"}""")).GetProperty("total").GetInt32());

        // Fechas en UTC como las envía el frontend: el día 2026-03-02 local de Ecuador (UTC-5) comienza a las 05:00Z.
        var porFecha = await Consultar("""{"page":1,"pageSize":10,"fechaInicio":"2026-03-02T05:00:00.000Z","fechaFin":"2026-03-03T05:00:00.000Z"}""");
        Assert.Equal(2, porFecha.GetProperty("total").GetInt32()); // el día final se incluye completo (días 2 y 3)
    }

    [Fact]
    public async Task SolicitudGetByFilters_UsuarioNoAdministradorSoloVeEntidadesDeSusGrupos()
    {
        await SembrarSolicitudesAsync();
        var visor = await CrearUsuarioAsync("visor@ejemplo.test");
        var grupo = await CrearGrupoAsync("G1");
        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadDos}}"}"""));
        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarUsuario", $$"""{"grupoId":{{grupo}},"entidadUsuarioId":{{visor}}}"""));

        var cuerpo = $$"""{"page":1,"pageSize":10,"UsuarioEntidadId":{{visor}},"UsuarioEntidadEmail":"visor@ejemplo.test"}""";
        var datos = Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", cuerpo));
        Assert.Equal(2, datos.GetProperty("total").GetInt32());
        Assert.All(datos.GetProperty("data").EnumerateArray(),
            i => Assert.Equal("Entidad Dos", i.GetProperty("solicitud").GetProperty("entidad").GetProperty("descripcion").GetString()));

        // Desactivar la entidad del grupo retira el acceso.
        Envoltura(await OkAsync(HttpMethod.Delete, "/Gestion/Grupo/QuitarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadDos}}"}"""));
        Assert.Equal(0, Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", cuerpo)).GetProperty("total").GetInt32());

        // Un usuario desconocido no ve nada.
        var desconocido = Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", """{"page":1,"pageSize":10,"UsuarioEntidadId":9999}"""));
        Assert.Equal(0, desconocido.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task SolicitudGetByFilters_PageSizeFueraDeRangoEsError400ConMensaje()
    {
        await SembrarBaseAsync();
        var (estado, json) = await EnviarAsync(HttpMethod.Post, "/Gestion/Solicitud/GetByFilters", """{"page":1,"pageSize":100000}""");

        Assert.Equal(HttpStatusCode.BadRequest, estado);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task SolicitudBuscarUnicoGuid_DevuelveDetalleBasicoPorIdDependienteOPorId()
    {
        var ids = await SembrarSolicitudesAsync();
        Guid dependiente;
        await using (var db = await fabrica.Fabrica.CrearDbContextEquisignerAsync())
            dependiente = (await db.Solicitudes.FirstAsync(s => s.Id == ids[0])).IdDependiente;

        foreach (var guid in new[] { dependiente, ids[0] })
        {
            var datos = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Solicitud/Buscar/Unico/Guid?guid={guid}"));
            Propiedades(datos, "solicitudId", "solicitud");
            Propiedades(datos.GetProperty("solicitud"), "id", "estado", "entidad", "email", "celular", "fechaIngreso", "urlFirma", "parametros");
            Assert.Equal(ids[0].ToString(), datos.GetProperty("solicitud").GetProperty("id").GetString());
            Propiedades(datos.GetProperty("solicitud").GetProperty("estado"), "id", "descripcion");
            Assert.Equal(JsonValueKind.Object, datos.GetProperty("solicitud").GetProperty("parametros").ValueKind);
        }

        var inexistente = await OkAsync(HttpMethod.Get, $"/Gestion/Solicitud/Buscar/Unico/Guid?guid={Guid.NewGuid()}");
        Assert.Equal(JsonValueKind.Null, Envoltura(inexistente, 404).ValueKind);

        var (estado, _) = await EnviarAsync(HttpMethod.Get, "/Gestion/Solicitud/Buscar/Unico/Guid?guid=no-es-guid");
        Assert.Equal(HttpStatusCode.BadRequest, estado);
    }

    [Fact]
    public async Task EstadoYEntidadBuscar_DevuelvenTodosLosCatalogosOrdenadosPorDescripcion()
    {
        await SembrarSolicitudesAsync();
        var estados = Envoltura(await OkAsync(HttpMethod.Get, "/Gestion/Estado/Buscar"));
        Assert.Equal(Equisigner.Core.Utilitarios.CodigosCatalogo.Estados.Todos.Count, estados.GetArrayLength());
        Propiedades(estados[0], "id", "descripcion");
        var descripciones = estados.EnumerateArray().Select(e => e.GetProperty("descripcion").GetString()!).ToList();
        Assert.Equal(descripciones.Order(StringComparer.Ordinal), descripciones);

        var entidades = Envoltura(await OkAsync(HttpMethod.Get, "/Gestion/Entidad/Buscar"));
        Propiedades(entidades[0], "id", "descripcion");
        Assert.Equal(["Entidad Dos", "Entidad Uno"], entidades.EnumerateArray().Select(e => e.GetProperty("descripcion").GetString()));
        Assert.Equal(JsonValueKind.String, entidades[0].GetProperty("id").ValueKind);
    }

    [Fact]
    public async Task DocumentoDescargar_DevuelveArregloDeBase64SinEnvoltura()
    {
        var ids = await SembrarSolicitudesAsync();

        var json = await OkAsync(HttpMethod.Get, $"/Gestion/Documento/Descargar?guid={ids[0]}");

        Assert.Equal(JsonValueKind.Array, json.ValueKind);
        Assert.Equal(2, json.GetArrayLength());
        foreach (var elemento in json.EnumerateArray())
        {
            Assert.Equal(JsonValueKind.String, elemento.ValueKind);
            var bytes = Convert.FromBase64String(elemento.GetString());
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        Assert.Equal(0, (await OkAsync(HttpMethod.Get, $"/Gestion/Documento/Descargar?guid={Guid.NewGuid()}")).GetArrayLength());
        Assert.Equal(0, (await OkAsync(HttpMethod.Get, $"/Gestion/Documento/Descargar?guid={ids[1]}")).GetArrayLength());
    }

    // ---------- Permisos y usuarios ----------

    [Fact]
    public async Task ObtenerPermisosByEmail_ConocidoYDesconocido()
    {
        await SembrarBaseAsync();
        await CrearUsuarioAsync("Admin@Ejemplo.test", permiso: 2, nombres: "Root");
        var inactivo = await CrearUsuarioAsync("inactivo@ejemplo.test");
        Envoltura(await OkAsync(HttpMethod.Put, "/Gestion/UsuarioEntidad/Actualizar", $$"""{"id":{{inactivo}},"estaActivo":false}"""));

        var datos = Envoltura(await OkAsync(HttpMethod.Get, "/Gestion/UsuarioEntidad/ObtenerPermisosByEmail?email=admin@ejemplo.test"));
        Propiedades(datos, "usuarioId", "email", "permiso");
        Propiedades(datos.GetProperty("permiso"), "id", "descripcion");
        Assert.Equal("Administrador", datos.GetProperty("permiso").GetProperty("descripcion").GetString());
        Assert.Equal("Admin@Ejemplo.test", datos.GetProperty("email").GetString());

        // Desconocido o inactivo: HTTP 200 con codigo != 200 y datos nulo (el frontend lo trata como "sin permisos").
        foreach (var email in new[] { "nadie@ejemplo.test", "inactivo@ejemplo.test" })
        {
            var sin = await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/ObtenerPermisosByEmail?email={email}");
            Assert.Equal(JsonValueKind.Null, Envoltura(sin, 404).ValueKind);
        }
    }

    [Fact]
    public async Task UsuarioEntidad_CrudCompletoConFormaDelContrato()
    {
        await SembrarBaseAsync();

        var permisos = Envoltura(await OkAsync(HttpMethod.Get, "/Gestion/UsuarioEntidad/PermisosVisualizacion"));
        Propiedades(permisos[0], "id", "descripcion");
        Assert.Contains("Administrador", permisos.EnumerateArray().Select(p => p.GetProperty("descripcion").GetString()));

        var crear = await OkAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/Crear",
            """{"nombres":"Ana","apellidos":"Paz","email":"ana@ejemplo.test","permisoVisualizacionId":1,"estaActivo":true}""");
        Assert.Equal(JsonValueKind.Null, Envoltura(crear).ValueKind);

        var lista = Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/GetByFilters",
            """{"page":1,"pageSize":10,"nombres":"an","apellidos":"PAZ","email":"ejemplo","estaActivo":true}"""));
        Propiedades(lista, "total", "page", "pageSize", "data");
        Assert.Equal(1, lista.GetProperty("total").GetInt32());
        var usuario = lista.GetProperty("data")[0];
        Propiedades(usuario, "id", "nombres", "apellidos", "email", "permisoVisualizacionId", "permisoVisualizacion", "estaActivo");
        Propiedades(usuario.GetProperty("permisoVisualizacion"), "id", "descripcion");
        var id = usuario.GetProperty("id").GetInt32();

        Assert.Equal(0, Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/GetByFilters", """{"page":1,"pageSize":10,"estaActivo":false}""")).GetProperty("total").GetInt32());

        var porId = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/GetById?id={id}"));
        Propiedades(porId, "id", "nombres", "apellidos", "email", "permisoVisualizacionId", "permisoVisualizacion", "estaActivo");

        // Actualización parcial: lo no enviado no cambia.
        Envoltura(await OkAsync(HttpMethod.Put, "/Gestion/UsuarioEntidad/Actualizar", $$"""{"id":{{id}},"nombres":"Luisa","estaActivo":false}"""));
        var actualizado = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/GetById?id={id}"));
        Assert.Equal("Luisa", actualizado.GetProperty("nombres").GetString());
        Assert.Equal("Paz", actualizado.GetProperty("apellidos").GetString());
        Assert.Equal("ana@ejemplo.test", actualizado.GetProperty("email").GetString());
        Assert.False(actualizado.GetProperty("estaActivo").GetBoolean());

        Envoltura(await OkAsync(HttpMethod.Delete, $"/Gestion/UsuarioEntidad/Eliminar?id={id}"));
        var (estado, error) = await EnviarAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/GetById?id={id}");
        Assert.Equal(HttpStatusCode.NotFound, estado);
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task UsuarioEntidad_ReglasDeNegocioDevuelvenMensajeEnError400()
    {
        await SembrarBaseAsync();
        var otro = await CrearUsuarioAsync("uno@ejemplo.test");
        await CrearUsuarioAsync("dos@ejemplo.test");

        // Correo duplicado (sin distinguir mayúsculas) al crear y al actualizar.
        var (e1, j1) = await EnviarAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/Crear",
            """{"nombres":"X","apellidos":"Y","email":"UNO@ejemplo.test","permisoVisualizacionId":1,"estaActivo":true}""");
        Assert.Equal(HttpStatusCode.BadRequest, e1);
        Assert.Contains("correo", j1.GetProperty("mensaje").GetString());

        var (e2, _) = await EnviarAsync(HttpMethod.Put, "/Gestion/UsuarioEntidad/Actualizar", $$"""{"id":{{otro}},"email":"dos@ejemplo.test"}""");
        Assert.Equal(HttpStatusCode.BadRequest, e2);

        // Validación: campos obligatorios, correo inválido, permiso inexistente.
        var (e3, j3) = await EnviarAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/Crear", """{"nombres":"","apellidos":"Y","email":"no-es-correo","permisoVisualizacionId":1}""");
        Assert.Equal(HttpStatusCode.BadRequest, e3);
        Assert.True(j3.GetProperty("errores").GetArrayLength() >= 2);

        var (e4, _) = await EnviarAsync(HttpMethod.Post, "/Gestion/UsuarioEntidad/Crear", """{"nombres":"A","apellidos":"B","email":"a@b.test","permisoVisualizacionId":77}""");
        Assert.Equal(HttpStatusCode.BadRequest, e4);

        var (e5, _) = await EnviarAsync(HttpMethod.Put, "/Gestion/UsuarioEntidad/Actualizar", """{"id":9999,"nombres":"Z"}""");
        Assert.Equal(HttpStatusCode.NotFound, e5);

        // Tras eliminar, el correo queda libre.
        Envoltura(await OkAsync(HttpMethod.Delete, $"/Gestion/UsuarioEntidad/Eliminar?id={otro}"));
        await CrearUsuarioAsync("uno@ejemplo.test");
    }

    // ---------- Grupos y asignaciones ----------

    [Fact]
    public async Task Grupo_CrudCompletoConFormaDelContrato()
    {
        await SembrarBaseAsync();
        var id = await CrearGrupoAsync("Corredores");

        var lista = Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/GetByFilters", """{"page":1,"pageSize":10,"nombreGrupo":"corre","estaActivo":true}"""));
        Propiedades(lista, "total", "page", "pageSize", "data");
        Propiedades(lista.GetProperty("data")[0], "id", "nombreGrupo", "estaActivo");
        Assert.True(lista.GetProperty("data")[0].GetProperty("estaActivo").GetBoolean());

        var detalle = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Grupo/GetById?id={id}"));
        Propiedades(detalle, "grupo"); // anidado en datos.grupo
        Propiedades(detalle.GetProperty("grupo"), "id", "nombreGrupo", "estaActivo");

        Envoltura(await OkAsync(HttpMethod.Put, "/Gestion/Grupo/Actualizar", $$"""{"id":{{id}},"nombreGrupo":"Nuevo","estaActivo":false}"""));
        var actualizado = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Grupo/GetById?id={id}")).GetProperty("grupo");
        Assert.Equal("Nuevo", actualizado.GetProperty("nombreGrupo").GetString());
        Assert.False(actualizado.GetProperty("estaActivo").GetBoolean());
        Assert.Equal(0, Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/GetByFilters", """{"page":1,"pageSize":10,"estaActivo":true}""")).GetProperty("total").GetInt32());

        Envoltura(await OkAsync(HttpMethod.Delete, $"/Gestion/Grupo/Eliminar?id={id}"));
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Get, $"/Gestion/Grupo/GetById?id={id}")).Estado);

        var (invalido, _) = await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/Crear", """{"nombreGrupo":"   "}""");
        Assert.Equal(HttpStatusCode.BadRequest, invalido);
    }

    [Fact]
    public async Task Grupo_AsignacionDeEntidadesYUsuarios_AltaBajaLogicaYReactivacion()
    {
        await SembrarSolicitudesAsync();
        var grupo = await CrearGrupoAsync("G");
        var usuario = await CrearUsuarioAsync("u@ejemplo.test");

        // Entidades
        var noAsignadas = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarNoAsignadasPorGrupo?grupoId={grupo}"));
        Assert.Equal(2, noAsignadas.GetArrayLength());
        Propiedades(noAsignadas[0], "id", "descripcion");

        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadUno}}"}"""));
        var (dup, _) = await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadUno}}"}""");
        Assert.Equal(HttpStatusCode.BadRequest, dup); // no se duplica

        var porGrupo = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarPorGrupo?grupoId={grupo}"));
        Propiedades(porGrupo[0], "entidadId", "descripcion", "conexionActiva");
        Assert.True(porGrupo[0].GetProperty("conexionActiva").GetBoolean());
        Assert.Equal(1, Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarNoAsignadasPorGrupo?grupoId={grupo}")).GetArrayLength());

        Envoltura(await OkAsync(HttpMethod.Delete, "/Gestion/Grupo/QuitarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadUno}}"}"""));
        porGrupo = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarPorGrupo?grupoId={grupo}"));
        Assert.False(porGrupo[0].GetProperty("conexionActiva").GetBoolean()); // sigue apareciendo, inactiva
        Assert.Equal(1, Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarNoAsignadasPorGrupo?grupoId={grupo}")).GetArrayLength());

        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadUno}}"}""")); // reactiva
        Assert.True(Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/Entidad/BuscarPorGrupo?grupoId={grupo}"))[0].GetProperty("conexionActiva").GetBoolean());

        // Usuarios
        var disponibles = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/BuscarNoAsignadosPorGrupo?grupoId={grupo}"));
        Propiedades(disponibles[0], "id", "nombres", "apellidos", "email");

        Envoltura(await OkAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarUsuario", $$"""{"grupoId":{{grupo}},"entidadUsuarioId":{{usuario}}}"""));
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarUsuario", $$"""{"grupoId":{{grupo}},"entidadUsuarioId":{{usuario}}}""")).Estado);

        var asignados = Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/BuscarPorGrupo?grupoId={grupo}"));
        Propiedades(asignados[0], "usuarioId", "nombres", "apellidos", "email", "conexionActiva");
        Assert.Equal(usuario, asignados[0].GetProperty("usuarioId").GetInt32());
        Assert.Equal(0, Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/BuscarNoAsignadosPorGrupo?grupoId={grupo}")).GetArrayLength());

        Envoltura(await OkAsync(HttpMethod.Delete, "/Gestion/Grupo/QuitarUsuario", $$"""{"grupoId":{{grupo}},"entidadUsuarioId":{{usuario}}}"""));
        Assert.False(Envoltura(await OkAsync(HttpMethod.Get, $"/Gestion/UsuarioEntidad/BuscarPorGrupo?grupoId={grupo}"))[0].GetProperty("conexionActiva").GetBoolean());

        // Errores: entidad, usuario y grupo inexistentes; quitar algo nunca asignado; ids inválidos.
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{Guid.NewGuid()}}"}""")).Estado);
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarUsuario", $$"""{"grupoId":{{grupo}},"entidadUsuarioId":999}""")).Estado);
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", $$"""{"grupoId":999,"entidadId":"{{entidadUno}}"}""")).Estado);
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Delete, "/Gestion/Grupo/QuitarEntidad", $$"""{"grupoId":{{grupo}},"entidadId":"{{entidadDos}}"}""")).Estado);
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(HttpMethod.Post, "/Gestion/Grupo/AgregarEntidad", """{"grupoId":0,"entidadId":"00000000-0000-0000-0000-000000000000"}""")).Estado);
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(HttpMethod.Get, "/Gestion/Entidad/BuscarPorGrupo?grupoId=999")).Estado);
    }

    [Fact]
    public async Task FachadaCors_PermiteElOrigenDelFrontendConfigurado()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Options, "/Gestion/Grupo/QuitarUsuario");
        peticion.Headers.Add("Origin", "http://localhost:4200");
        peticion.Headers.Add("Access-Control-Request-Method", "DELETE");
        peticion.Headers.Add("Access-Control-Request-Headers", "content-type");

        using var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal("http://localhost:4200", respuesta.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("DELETE", string.Join(",", respuesta.Headers.GetValues("Access-Control-Allow-Methods")));
    }
}
