using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRfqPortalProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "condiciones_json",
                table: "requerimiento_rfqs",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "cantidad_ofrecida",
                table: "requerimiento_rfq_lineas",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "disponibilidad",
                table: "requerimiento_rfq_lineas",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "fecha_entrega",
                table: "requerimiento_rfq_lineas",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "flete_monto",
                table: "requerimiento_rfq_lineas",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "iva_pct",
                table: "requerimiento_rfq_lineas",
                type: "numeric(9,4)",
                precision: 9,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "modo_entrega",
                table: "requerimiento_rfq_lineas",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "requerimiento_rfq_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    token = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    task_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_requerimiento_rfq_tokens", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_requerimiento_rfq_tokens_tenant_id_task_item_id",
                table: "requerimiento_rfq_tokens",
                columns: new[] { "tenant_id", "task_item_id" });

            migrationBuilder.CreateIndex(
                name: "ix_requerimiento_rfq_tokens_token",
                table: "requerimiento_rfq_tokens",
                column: "token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "requerimiento_rfq_tokens");

            migrationBuilder.DropColumn(
                name: "condiciones_json",
                table: "requerimiento_rfqs");

            migrationBuilder.DropColumn(
                name: "cantidad_ofrecida",
                table: "requerimiento_rfq_lineas");

            migrationBuilder.DropColumn(
                name: "disponibilidad",
                table: "requerimiento_rfq_lineas");

            migrationBuilder.DropColumn(
                name: "fecha_entrega",
                table: "requerimiento_rfq_lineas");

            migrationBuilder.DropColumn(
                name: "flete_monto",
                table: "requerimiento_rfq_lineas");

            migrationBuilder.DropColumn(
                name: "iva_pct",
                table: "requerimiento_rfq_lineas");

            migrationBuilder.DropColumn(
                name: "modo_entrega",
                table: "requerimiento_rfq_lineas");
        }
    }
}
