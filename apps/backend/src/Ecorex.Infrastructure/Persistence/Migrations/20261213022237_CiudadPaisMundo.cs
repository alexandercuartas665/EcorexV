using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CiudadPaisMundo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "pais",
                table: "ciudades",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "Colombia");

            migrationBuilder.CreateIndex(
                name: "ix_ciudades_pais_nombre",
                table: "ciudades",
                columns: new[] { "pais", "nombre" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ciudades_pais_nombre",
                table: "ciudades");

            migrationBuilder.DropColumn(
                name: "pais",
                table: "ciudades");
        }
    }
}
