using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Equisigner.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217155807_InicialEquisigner : Migration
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
                IdLegacy = table.Column<long>(type: "bigint", nullable: true),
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
                Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Activo = table.Column<bool>(type: "bit", nullable: false),
                IdLegacy = table.Column<long>(type: "bigint", nullable: true),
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
                IdLegacy = table.Column<long>(type: "bigint", nullable: true),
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
            name: "Tipo",
            schema: "Equisigner",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Activo = table.Column<bool>(type: "bit", nullable: false),
                IdLegacy = table.Column<long>(type: "bigint", nullable: true),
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
                IdLegacy = table.Column<long>(type: "bigint", nullable: true),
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
                Base64 = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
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
            name: "IX_Estado_IdLegacy",
            schema: "Equisigner",
            table: "Estado",
            column: "IdLegacy",
            unique: true,
            filter: "[IdLegacy] IS NOT NULL");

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
