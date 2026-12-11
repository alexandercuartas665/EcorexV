using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class PronosticosMezcla : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "mezcla",
                table: "pronostico_resultados",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "avance_json",
                table: "pronostico_corridas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pronostico_elecciones",
                columns: table => new
                {
                    modelo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    elegido_por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    elegido_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_elecciones", x => new { x.modelo_id, x.articulo });
                    table.ForeignKey(
                        name: "fk_pronostico_elecciones_pronostico_modelos_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "pronostico_modelos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pronostico_elecciones");

            migrationBuilder.DropColumn(
                name: "mezcla",
                table: "pronostico_resultados");

            migrationBuilder.DropColumn(
                name: "avance_json",
                table: "pronostico_corridas");
        }
    }
}
