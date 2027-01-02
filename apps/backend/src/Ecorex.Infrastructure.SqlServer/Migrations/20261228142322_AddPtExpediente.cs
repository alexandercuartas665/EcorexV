using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPtExpediente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "alertas",
                table: "pt_archivos",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "aviso_cliente",
                table: "pt_archivos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "movido_a_archivo_id",
                table: "pt_archivos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "movido_de_archivo_id",
                table: "pt_archivos",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "alertas",
                table: "pt_archivos");

            migrationBuilder.DropColumn(
                name: "aviso_cliente",
                table: "pt_archivos");

            migrationBuilder.DropColumn(
                name: "movido_a_archivo_id",
                table: "pt_archivos");

            migrationBuilder.DropColumn(
                name: "movido_de_archivo_id",
                table: "pt_archivos");
        }
    }
}
