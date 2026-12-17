using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Equisigner.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217162209_AgregarModuloGestion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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

        migrationBuilder.InsertData(
            schema: "Equisigner",
            table: "PermisoVisualizacion",
            columns: new[] { "Id", "Descripcion" },
            values: new object[,]
            {
                { 1, "Visualizador" },
                { 2, "Administrador" }
            });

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
            name: "IX_PermisoVisualizacion_Descripcion",
            schema: "Equisigner",
            table: "PermisoVisualizacion",
            column: "Descripcion",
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
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GrupoEntidad",
            schema: "Equisigner");

        migrationBuilder.DropTable(
            name: "GrupoUsuarioEntidad",
            schema: "Equisigner");

        migrationBuilder.DropTable(
            name: "Grupo",
            schema: "Equisigner");

        migrationBuilder.DropTable(
            name: "UsuarioEntidad",
            schema: "Equisigner");

        migrationBuilder.DropTable(
            name: "PermisoVisualizacion",
            schema: "Equisigner");
    }
}
