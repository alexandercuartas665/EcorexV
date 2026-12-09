using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingTikTok : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "opciones_canal",
                table: "marketing_publications",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tik_tok_connection_id",
                table: "marketing_publications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "marketing_tik_tok_connections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    open_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    username = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    display_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    avatar_url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    access_token_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    access_expires_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    refresh_token_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    refresh_expires_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    scopes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    last_validated_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    paused_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    paused_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    max_por_dia = table.Column<int>(type: "int", nullable: false),
                    minutos_entre = table.Column<int>(type: "int", nullable: false),
                    minutos_variacion = table.Column<int>(type: "int", nullable: false),
                    hora_inicio = table.Column<TimeOnly>(type: "time", nullable: false),
                    hora_fin = table.Column<TimeOnly>(type: "time", nullable: false),
                    revisar_promesas_salud = table.Column<bool>(type: "bit", nullable: false),
                    created_by_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_tik_tok_connections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tik_tok_app_configs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    client_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    client_secret_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    auditada = table.Column<bool>(type: "bit", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tik_tok_app_configs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_tik_tok_connections_tenant_id_open_id",
                table: "marketing_tik_tok_connections",
                columns: new[] { "tenant_id", "open_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marketing_tik_tok_connections");

            migrationBuilder.DropTable(
                name: "tik_tok_app_configs");

            migrationBuilder.DropColumn(
                name: "opciones_canal",
                table: "marketing_publications");

            migrationBuilder.DropColumn(
                name: "tik_tok_connection_id",
                table: "marketing_publications");
        }
    }
}
