using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPtSuspenderYRecordar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "dias_deshacer",
                table: "pt_parametros_anio",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dias_recordatorio",
                table: "pt_parametros_anio",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "gerente_suspende",
                table: "pt_parametros_anio",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "estado_previo",
                table: "pt_encargos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lateral_en",
                table: "pt_encargos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lateral_motivo",
                table: "pt_encargos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lateral_por",
                table: "pt_encargos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "dias_deshacer",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "dias_recordatorio",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "gerente_suspende",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "estado_previo",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "lateral_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "lateral_motivo",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "lateral_por",
                table: "pt_encargos");
        }
    }
}
