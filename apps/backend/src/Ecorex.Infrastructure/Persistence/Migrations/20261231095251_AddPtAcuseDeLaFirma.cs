using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtAcuseDeLaFirma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "firma_carga_acuse",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "de_la_firma",
                table: "pt_acuses",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "firma_carga_acuse",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "de_la_firma",
                table: "pt_acuses");
        }
    }
}
