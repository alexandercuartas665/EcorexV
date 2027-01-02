using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtInteligenciaArtificial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ia_agente_id",
                table: "pt_parametros_anio",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ia_con_nombres",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ia_eeff",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ia_metodo",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ia_redactar",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fuente_leida",
                table: "pt_encargo_cifras",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "de_ia",
                table: "pt_documento_secciones",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "revision_ia",
                table: "pt_analisis",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "revision_ia_en",
                table: "pt_analisis",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "revision_ia_por",
                table: "pt_analisis",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "revision_ia_sobre",
                table: "pt_analisis",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ia_agente_id",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "ia_con_nombres",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "ia_eeff",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "ia_metodo",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "ia_redactar",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "fuente_leida",
                table: "pt_encargo_cifras");

            migrationBuilder.DropColumn(
                name: "de_ia",
                table: "pt_documento_secciones");

            migrationBuilder.DropColumn(
                name: "revision_ia",
                table: "pt_analisis");

            migrationBuilder.DropColumn(
                name: "revision_ia_en",
                table: "pt_analisis");

            migrationBuilder.DropColumn(
                name: "revision_ia_por",
                table: "pt_analisis");

            migrationBuilder.DropColumn(
                name: "revision_ia_sobre",
                table: "pt_analisis");
        }
    }
}
