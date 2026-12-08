using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMttoCustodia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "custodia",
                table: "mtto_equipos",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "EnSitio");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "custodia_desde",
                table: "mtto_equipos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "recogida_subcategoria_id",
                table: "mtto_ajustes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "mtto_movimientos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    desde = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    hacia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    persona = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    observacion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    task_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    form_response_id = table.Column<Guid>(type: "uuid", nullable: true),
                    registrado_por = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_movimientos", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_movimientos_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_movimientos_equipo_id",
                table: "mtto_movimientos",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_movimientos_tenant_id_equipo_id_fecha",
                table: "mtto_movimientos",
                columns: new[] { "tenant_id", "equipo_id", "fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mtto_movimientos");

            migrationBuilder.DropColumn(
                name: "custodia",
                table: "mtto_equipos");

            migrationBuilder.DropColumn(
                name: "custodia_desde",
                table: "mtto_equipos");

            migrationBuilder.DropColumn(
                name: "recogida_subcategoria_id",
                table: "mtto_ajustes");
        }
    }
}
