using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtPedidoReapertura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "pedido_en",
                table: "pt_formularios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pedido_motivo",
                table: "pt_formularios",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pedido_por",
                table: "pt_formularios",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pedido_respuesta",
                table: "pt_formularios",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "pedido_en",
                table: "pt_formularios");

            migrationBuilder.DropColumn(
                name: "pedido_motivo",
                table: "pt_formularios");

            migrationBuilder.DropColumn(
                name: "pedido_por",
                table: "pt_formularios");

            migrationBuilder.DropColumn(
                name: "pedido_respuesta",
                table: "pt_formularios");
        }
    }
}
