using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Equisigner.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Equisigner");

            migrationBuilder.CreateTable(
                name: "Aplicacion",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoIntegracion = table.Column<long>(type: "bigint", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UrlRedireccion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Metodos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Aplicacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CatalogoCredencial",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Token = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Token2 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Contrasena = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Otp = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Identificador = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Entorno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PlantillaHtml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoCredencial", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Certificado",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Clave = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Acronimo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Archivo = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Certificado", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cliente",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Provincia = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Ciudad = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliente", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Estado",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estado", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Grupo",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreGrupo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EstaActivo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Grupo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntentoFirma",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GuidOrigen = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContextoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SignUuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResultadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FechaFinalizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentoFirma", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Menu",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Acronimo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Icono = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Ruta = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Menu", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermisoVisualizacion",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermisoVisualizacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tipo",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tipo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioPortal",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Rol = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioPortal", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebhookEnvio",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudFirmadaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdEvento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Evento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Intento = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CabecerasEnviadas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CuerpoEnviado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaIntento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DuracionMs = table.Column<int>(type: "int", nullable: false),
                    CodigoHttp = table.Column<int>(type: "int", nullable: true),
                    Exitoso = table.Column<bool>(type: "bit", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RespuestaCuerpo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Configuracion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebhookEnvio", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Entidad",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AplicacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CodigoIntegracion = table.Column<long>(type: "bigint", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Clase = table.Column<int>(type: "int", nullable: false),
                    SubClase = table.Column<int>(type: "int", nullable: false),
                    MesesVigencia = table.Column<int>(type: "int", nullable: false),
                    Otp = table.Column<int>(type: "int", nullable: true),
                    PosicionFirma = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SubirGestorDocumental = table.Column<int>(type: "int", nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    TipoDocumentoEnvio = table.Column<int>(type: "int", nullable: false),
                    TextoContenido = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoAceptacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoRechazo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoExpirado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoRecordatorio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TramaSubidaGestorDocumental = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TramaDescargaGestorDocumental = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Entidad_Aplicacion_AplicacionId",
                        column: x => x.AplicacionId,
                        principalSchema: "Equisigner",
                        principalTable: "Aplicacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioEntidad",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PermisoVisualizacionId = table.Column<int>(type: "int", nullable: false),
                    EstaActivo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioEntidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsuarioEntidad_PermisoVisualizacion_PermisoVisualizacionId",
                        column: x => x.PermisoVisualizacionId,
                        principalSchema: "Equisigner",
                        principalTable: "PermisoVisualizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioPortalMenu",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioPortalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MenuId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioPortalMenu", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsuarioPortalMenu_Menu_MenuId",
                        column: x => x.MenuId,
                        principalSchema: "Equisigner",
                        principalTable: "Menu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UsuarioPortalMenu_UsuarioPortal_UsuarioPortalId",
                        column: x => x.UsuarioPortalId,
                        principalSchema: "Equisigner",
                        principalTable: "UsuarioPortal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionFirmaMasiva",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    RutaEntrada = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    GuardarFirmadosEnSalida = table.Column<bool>(type: "bit", nullable: false),
                    RutaSalida = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionFirmaMasiva", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionFirmaMasiva_RutaSalida", "[GuardarFirmadosEnSalida] = 0 OR ([RutaSalida] IS NOT NULL AND LTRIM(RTRIM([RutaSalida])) <> '')");
                    table.ForeignKey(
                        name: "FK_ConfiguracionFirmaMasiva_Entidad_EntidadId",
                        column: x => x.EntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GrupoEntidad",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupoId = table.Column<int>(type: "int", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConexionActiva = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrupoEntidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrupoEntidad_Entidad_EntidadId",
                        column: x => x.EntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GrupoEntidad_Grupo_GrupoId",
                        column: x => x.GrupoId,
                        principalSchema: "Equisigner",
                        principalTable: "Grupo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoteFirmaMasiva",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreArchivoExcel = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    RutaEntrada = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ClaveIdempotencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EnProceso = table.Column<bool>(type: "bit", nullable: false),
                    TotalDocumentos = table.Column<int>(type: "int", nullable: false),
                    Enviados = table.Column<int>(type: "int", nullable: false),
                    Errores = table.Column<int>(type: "int", nullable: false),
                    UsuarioEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    HangfireJobId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FechaInicioProceso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaFinProceso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EsEliminado = table.Column<bool>(type: "bit", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoteFirmaMasiva", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoteFirmaMasiva_Entidad_EntidadId",
                        column: x => x.EntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reproceso",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudIdDependiente = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Trama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Mensaje = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reproceso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reproceso_Entidad_EntidadId",
                        column: x => x.EntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Reproceso_Estado_EstadoId",
                        column: x => x.EstadoId,
                        principalSchema: "Equisigner",
                        principalTable: "Estado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Solicitud",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubEntidadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdDependiente = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FechaIngreso = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaVigencia = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IngresoGestorDocumental = table.Column<int>(type: "int", nullable: true),
                    DescripcionIngresoGestorDocumental = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignUuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DocId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UrlFirma = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SolicitudValida = table.Column<int>(type: "int", nullable: true),
                    EmailNotificantes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Pagina = table.Column<int>(type: "int", nullable: true),
                    FirmarP12 = table.Column<int>(type: "int", nullable: true),
                    FirmanteFirmarP12 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WebhookUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Solicitud", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Solicitud_Entidad_EntidadId",
                        column: x => x.EntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Solicitud_Entidad_SubEntidadId",
                        column: x => x.SubEntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "Entidad",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Solicitud_Estado_EstadoId",
                        column: x => x.EstadoId,
                        principalSchema: "Equisigner",
                        principalTable: "Estado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Solicitud_Tipo_TipoId",
                        column: x => x.TipoId,
                        principalSchema: "Equisigner",
                        principalTable: "Tipo",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GrupoUsuarioEntidad",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupoId = table.Column<int>(type: "int", nullable: false),
                    UsuarioEntidadId = table.Column<int>(type: "int", nullable: false),
                    ConexionActiva = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrupoUsuarioEntidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrupoUsuarioEntidad_Grupo_GrupoId",
                        column: x => x.GrupoId,
                        principalSchema: "Equisigner",
                        principalTable: "Grupo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GrupoUsuarioEntidad_UsuarioEntidad_UsuarioEntidadId",
                        column: x => x.UsuarioEntidadId,
                        principalSchema: "Equisigner",
                        principalTable: "UsuarioEntidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoteFirmaMasivaDetalle",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FilaExcel = table.Column<int>(type: "int", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CorreoCopia = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ArchivoPdf = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CopiadoSalida = table.Column<bool>(type: "bit", nullable: false),
                    FechaCopiadoSalida = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoteFirmaMasivaDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoteFirmaMasivaDetalle_LoteFirmaMasiva_LoteId",
                        column: x => x.LoteId,
                        principalSchema: "Equisigner",
                        principalTable: "LoteFirmaMasiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudDetalle",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EstadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdDependiente = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FechaIngreso = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaVigencia = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IngresoGestorDocumental = table.Column<int>(type: "int", nullable: true),
                    DescripcionIngresoGestorDocumental = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignUuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DocId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UrlFirma = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SolicitudValida = table.Column<int>(type: "int", nullable: true),
                    EmailNotificantes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudDetalle_Estado_EstadoId",
                        column: x => x.EstadoId,
                        principalSchema: "Equisigner",
                        principalTable: "Estado",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudDetalle_Solicitud_SolicitudId",
                        column: x => x.SolicitudId,
                        principalSchema: "Equisigner",
                        principalTable: "Solicitud",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Documento",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SolicitudDetalleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RutaArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tamano = table.Column<long>(type: "bigint", nullable: true),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Documento_SolicitudDetalle_SolicitudDetalleId",
                        column: x => x.SolicitudDetalleId,
                        principalSchema: "Equisigner",
                        principalTable: "SolicitudDetalle",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Documento_Solicitud_SolicitudId",
                        column: x => x.SolicitudId,
                        principalSchema: "Equisigner",
                        principalTable: "Solicitud",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Reintento",
                schema: "Equisigner",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SolicitudDetalleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Trama = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reintento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reintento_SolicitudDetalle_SolicitudDetalleId",
                        column: x => x.SolicitudDetalleId,
                        principalSchema: "Equisigner",
                        principalTable: "SolicitudDetalle",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Reintento_Solicitud_SolicitudId",
                        column: x => x.SolicitudId,
                        principalSchema: "Equisigner",
                        principalTable: "Solicitud",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "Equisigner",
                table: "Estado",
                columns: new[] { "Id", "Activo", "Codigo", "CreadoPor", "Descripcion", "EliminadoPor", "EsEliminado", "FechaCreacion", "FechaEliminacion", "FechaModificacion", "ModificadoPor" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0001-000000000001"), true, "GUARDADO", new Guid("00000000-0000-0000-0000-000000000000"), "Guardado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000002"), true, "CANCELADO", new Guid("00000000-0000-0000-0000-000000000000"), "Cancelado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000003"), true, "FALLIDO", new Guid("00000000-0000-0000-0000-000000000000"), "Fallido", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000004"), true, "RECHAZADO", new Guid("00000000-0000-0000-0000-000000000000"), "Rechazado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000005"), true, "FIRMADO", new Guid("00000000-0000-0000-0000-000000000000"), "Firmado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000006"), true, "ENVIADO", new Guid("00000000-0000-0000-0000-000000000000"), "Enviado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000007"), true, "REPROCESAR", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesar", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000008"), true, "REPROCESADO_EXITOSO", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesado exitoso", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000009"), true, "REPROCESADO_FALLIDO", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesado fallido", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000010"), true, "REPROCESADO_ENVIADO", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesado enviado", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000011"), true, "REPROCESAR_FINANZAS", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesar finanzas", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0001-000000000012"), true, "REPROCESAR_FINANZAS_EXITOSO", new Guid("00000000-0000-0000-0000-000000000000"), "Reprocesar finanzas exitoso", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null }
                });

            migrationBuilder.InsertData(
                schema: "Equisigner",
                table: "PermisoVisualizacion",
                columns: new[] { "Id", "Descripcion" },
                values: new object[,]
                {
                    { 1, "Visualizador" },
                    { 2, "Administrador" }
                });

            migrationBuilder.InsertData(
                schema: "Equisigner",
                table: "Tipo",
                columns: new[] { "Id", "Activo", "Codigo", "CreadoPor", "Descripcion", "EliminadoPor", "EsEliminado", "FechaCreacion", "FechaEliminacion", "FechaModificacion", "ModificadoPor" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0002-000000000001"), true, "MAESTRA", new Guid("00000000-0000-0000-0000-000000000000"), "Maestra", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null },
                    { new Guid("00000000-0000-0000-0002-000000000002"), true, "NORMAL", new Guid("00000000-0000-0000-0000-000000000000"), "Normal", null, false, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoCredencial_Identificador",
                schema: "Equisigner",
                table: "CatalogoCredencial",
                column: "Identificador",
                unique: true,
                filter: "[Identificador] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_Identificacion",
                schema: "Equisigner",
                table: "Cliente",
                column: "Identificacion",
                unique: true,
                filter: "[Identificacion] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ConfiguracionFirmaMasiva_EntidadId",
                schema: "Equisigner",
                table: "ConfiguracionFirmaMasiva",
                column: "EntidadId",
                unique: true,
                filter: "[EsEliminado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Documento_SolicitudDetalleId",
                schema: "Equisigner",
                table: "Documento",
                column: "SolicitudDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Documento_SolicitudId",
                schema: "Equisigner",
                table: "Documento",
                column: "SolicitudId");

            migrationBuilder.CreateIndex(
                name: "IX_Entidad_AplicacionId",
                schema: "Equisigner",
                table: "Entidad",
                column: "AplicacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Entidad_Codigo",
                schema: "Equisigner",
                table: "Entidad",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Estado_Codigo",
                schema: "Equisigner",
                table: "Estado",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GrupoEntidad_EntidadId",
                schema: "Equisigner",
                table: "GrupoEntidad",
                column: "EntidadId");

            migrationBuilder.CreateIndex(
                name: "IX_GrupoEntidad_GrupoId_EntidadId",
                schema: "Equisigner",
                table: "GrupoEntidad",
                columns: new[] { "GrupoId", "EntidadId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GrupoUsuarioEntidad_GrupoId_UsuarioEntidadId",
                schema: "Equisigner",
                table: "GrupoUsuarioEntidad",
                columns: new[] { "GrupoId", "UsuarioEntidadId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GrupoUsuarioEntidad_UsuarioEntidadId",
                schema: "Equisigner",
                table: "GrupoUsuarioEntidad",
                column: "UsuarioEntidadId");

            migrationBuilder.CreateIndex(
                name: "IX_IntentoFirma_Tipo_GuidOrigen",
                schema: "Equisigner",
                table: "IntentoFirma",
                columns: new[] { "Tipo", "GuidOrigen" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_LoteFirmaMasiva_ClaveIdempotencia",
                schema: "Equisigner",
                table: "LoteFirmaMasiva",
                column: "ClaveIdempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_LoteFirmaMasiva_EntidadEnProceso",
                schema: "Equisigner",
                table: "LoteFirmaMasiva",
                column: "EntidadId",
                unique: true,
                filter: "[EnProceso] = 1 AND [EsEliminado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LoteFirmaMasivaDetalle_SolicitudId",
                schema: "Equisigner",
                table: "LoteFirmaMasivaDetalle",
                column: "SolicitudId");

            migrationBuilder.CreateIndex(
                name: "UX_LoteFirmaMasivaDetalle_LoteFila",
                schema: "Equisigner",
                table: "LoteFirmaMasivaDetalle",
                columns: new[] { "LoteId", "FilaExcel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermisoVisualizacion_Descripcion",
                schema: "Equisigner",
                table: "PermisoVisualizacion",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reintento_SolicitudDetalleId",
                schema: "Equisigner",
                table: "Reintento",
                column: "SolicitudDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Reintento_SolicitudId",
                schema: "Equisigner",
                table: "Reintento",
                column: "SolicitudId");

            migrationBuilder.CreateIndex(
                name: "IX_Reproceso_EntidadId",
                schema: "Equisigner",
                table: "Reproceso",
                column: "EntidadId");

            migrationBuilder.CreateIndex(
                name: "IX_Reproceso_EstadoId",
                schema: "Equisigner",
                table: "Reproceso",
                column: "EstadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitud_EntidadId",
                schema: "Equisigner",
                table: "Solicitud",
                column: "EntidadId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitud_EstadoId",
                schema: "Equisigner",
                table: "Solicitud",
                column: "EstadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitud_SubEntidadId",
                schema: "Equisigner",
                table: "Solicitud",
                column: "SubEntidadId");

            migrationBuilder.CreateIndex(
                name: "IX_Solicitud_TipoId",
                schema: "Equisigner",
                table: "Solicitud",
                column: "TipoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudDetalle_EstadoId",
                schema: "Equisigner",
                table: "SolicitudDetalle",
                column: "EstadoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudDetalle_SolicitudId",
                schema: "Equisigner",
                table: "SolicitudDetalle",
                column: "SolicitudId");

            migrationBuilder.CreateIndex(
                name: "IX_Tipo_Codigo",
                schema: "Equisigner",
                table: "Tipo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioEntidad_PermisoVisualizacionId",
                schema: "Equisigner",
                table: "UsuarioEntidad",
                column: "PermisoVisualizacionId");

            migrationBuilder.CreateIndex(
                name: "UX_UsuarioEntidad_Email",
                schema: "Equisigner",
                table: "UsuarioEntidad",
                column: "Email",
                unique: true,
                filter: "[EsEliminado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPortalMenu_MenuId",
                schema: "Equisigner",
                table: "UsuarioPortalMenu",
                column: "MenuId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPortalMenu_UsuarioPortalId",
                schema: "Equisigner",
                table: "UsuarioPortalMenu",
                column: "UsuarioPortalId");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEnvio_IdEvento",
                schema: "Equisigner",
                table: "WebhookEnvio",
                column: "IdEvento");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEnvio_SolicitudId",
                schema: "Equisigner",
                table: "WebhookEnvio",
                column: "SolicitudId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogoCredencial",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Certificado",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Cliente",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "ConfiguracionFirmaMasiva",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Documento",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "GrupoEntidad",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "GrupoUsuarioEntidad",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "IntentoFirma",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "LoteFirmaMasivaDetalle",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Reintento",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Reproceso",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "UsuarioPortalMenu",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "WebhookEnvio",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Grupo",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "UsuarioEntidad",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "LoteFirmaMasiva",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "SolicitudDetalle",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Menu",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "UsuarioPortal",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "PermisoVisualizacion",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Solicitud",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Entidad",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Estado",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Tipo",
                schema: "Equisigner");

            migrationBuilder.DropTable(
                name: "Aplicacion",
                schema: "Equisigner");
        }
    }
}
