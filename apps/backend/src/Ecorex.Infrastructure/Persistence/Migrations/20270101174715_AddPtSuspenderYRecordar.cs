using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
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
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dias_recordatorio",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "gerente_suspende",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "estado_previo",
                table: "pt_encargos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lateral_en",
                table: "pt_encargos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lateral_motivo",
                table: "pt_encargos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lateral_por",
                table: "pt_encargos",
                type: "character varying(200)",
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
