using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class PronosticosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "cada_dias",
                table: "pronostico_resultados",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ciegas_json",
                table: "pronostico_resultados",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "costo",
                table: "pronostico_resultados",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dias_entrega",
                table: "pronostico_resultados",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "proveedor",
                table: "pronostico_resultados",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ultima_venta",
                table: "pronostico_resultados",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "valor12",
                table: "pronostico_resultados",
                type: "decimal(28,4)",
                precision: 28,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "dias_entrega",
                table: "pronostico_modelos",
                type: "int",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<int>(
                name: "nivel_a",
                table: "pronostico_modelos",
                type: "int",
                nullable: false,
                defaultValue: 98);

            migrationBuilder.AddColumn<int>(
                name: "nivel_b",
                table: "pronostico_modelos",
                type: "int",
                nullable: false,
                defaultValue: 95);

            migrationBuilder.AddColumn<int>(
                name: "nivel_c",
                table: "pronostico_modelos",
                type: "int",
                nullable: false,
                defaultValue: 90);

            migrationBuilder.CreateTable(
                name: "pronostico_articulos",
                columns: table => new
                {
                    modelo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    importancia = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    dias_entrega = table.Column<int>(type: "int", nullable: true),
                    costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    proveedor = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_articulos", x => new { x.modelo_id, x.articulo });
                    table.ForeignKey(
                        name: "fk_pronostico_articulos_pronostico_modelos_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "pronostico_modelos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pronostico_envios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    modelo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    sugerida = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    requerimiento_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    enviado_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    liberado_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_envios", x => x.id);
                    table.ForeignKey(
                        name: "fk_pronostico_envios_pronostico_modelos_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "pronostico_modelos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_envios_modelo_id_articulo",
                table: "pronostico_envios",
                columns: new[] { "modelo_id", "articulo" });

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_envios_tenant_id",
                table: "pronostico_envios",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pronostico_articulos");

            migrationBuilder.DropTable(
                name: "pronostico_envios");

            migrationBuilder.DropColumn(
                name: "cada_dias",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "ciegas_json",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "costo",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "dias_entrega",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "proveedor",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "ultima_venta",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "valor12",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "dias_entrega",
                table: "pronostico_modelos");

            migrationBuilder.DropColumn(
                name: "nivel_a",
                table: "pronostico_modelos");

            migrationBuilder.DropColumn(
                name: "nivel_b",
                table: "pronostico_modelos");

            migrationBuilder.DropColumn(
                name: "nivel_c",
                table: "pronostico_modelos");
        }
    }
}
