using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtOpcionesSujecion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "dias_elaboracion",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "jnc_solo_tope_jnc",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "no_reflejadas_jnc_obligan",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "jnc_solo_tope_jnc",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "no_reflejadas_jnc_obligan",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "dias_elaboracion",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "jnc_solo_tope_jnc",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "no_reflejadas_jnc_obligan",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "jnc_solo_tope_jnc",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "no_reflejadas_jnc_obligan",
                table: "pt_encargos");
        }
    }
}
