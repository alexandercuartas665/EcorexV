using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMantenimientosProgramacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mtto_actividades",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    programacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    titulo = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    task_item_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    task_number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_actividades", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_actividades_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mtto_ajustes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    subcategoria_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_ajustes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "mtto_programaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cada = table.Column<int>(type: "int", nullable: true),
                    unidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    proxima_fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    anticipa_dias = table.Column<int>(type: "int", nullable: false),
                    disparo_fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    modo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tecnico_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    activa = table.Column<bool>(type: "bit", nullable: false),
                    ultimo_error = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_programaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_programaciones_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_actividades_equipo_id",
                table: "mtto_actividades",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_actividades_task_item_id",
                table: "mtto_actividades",
                column: "task_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_actividades_tenant_id_equipo_id_fecha",
                table: "mtto_actividades",
                columns: new[] { "tenant_id", "equipo_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_actividades_tenant_id_programacion_id_fecha",
                table: "mtto_actividades",
                columns: new[] { "tenant_id", "programacion_id", "fecha" },
                unique: true,
                filter: "[programacion_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_ajustes_tenant_id",
                table: "mtto_ajustes",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mtto_programaciones_activa_disparo_fecha",
                table: "mtto_programaciones",
                columns: new[] { "activa", "disparo_fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_programaciones_equipo_id",
                table: "mtto_programaciones",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_programaciones_tenant_id_equipo_id",
                table: "mtto_programaciones",
                columns: new[] { "tenant_id", "equipo_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mtto_actividades");

            migrationBuilder.DropTable(
                name: "mtto_ajustes");

            migrationBuilder.DropTable(
                name: "mtto_programaciones");
        }
    }
}
