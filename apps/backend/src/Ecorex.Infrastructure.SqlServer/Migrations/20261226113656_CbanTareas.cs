using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class CbanTareas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "agente_pdf_id",
                table: "cban_ajustes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "subcategoria_tareas_id",
                table: "cban_ajustes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "cban_tareas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renglon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tipo = table.Column<int>(type: "int", nullable: false),
                    tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    task_item_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    task_number = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    cerrada_el = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_tareas", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_tareas_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cban_tareas_conciliacion_id",
                table: "cban_tareas",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_tareas_tenant_id_conciliacion_id",
                table: "cban_tareas",
                columns: new[] { "tenant_id", "conciliacion_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cban_tareas");

            migrationBuilder.DropColumn(
                name: "agente_pdf_id",
                table: "cban_ajustes");

            migrationBuilder.DropColumn(
                name: "subcategoria_tareas_id",
                table: "cban_ajustes");
        }
    }
}
