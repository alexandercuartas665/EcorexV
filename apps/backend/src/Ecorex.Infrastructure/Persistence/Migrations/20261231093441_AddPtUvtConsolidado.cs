using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtUvtConsolidado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "cbc_uvt_anterior",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "uvt_anterior",
                table: "pt_parametros_anio",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "cbc_uvt_anterior",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cbc_uvt_anterior",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "uvt_anterior",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "cbc_uvt_anterior",
                table: "pt_encargos");
        }
    }
}
