using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPtAccesosYSumas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "suma_exigida",
                table: "pt_parametros_anio",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tolerancia_suma",
                table: "pt_parametros_anio",
                type: "decimal(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "anulada_en",
                table: "pt_invitaciones",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "suma_exigida",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "tolerancia_suma",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "anulada_en",
                table: "pt_invitaciones");
        }
    }
}
