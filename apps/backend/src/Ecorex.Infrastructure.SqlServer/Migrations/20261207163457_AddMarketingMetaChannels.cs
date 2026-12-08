using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingMetaChannels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "formato",
                table: "marketing_publications",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "meta_connection_id",
                table: "marketing_publications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "permalink",
                table: "marketing_publications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "marketing_meta_connections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    page_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    page_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ig_user_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ig_username = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    mode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    access_token_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    own_app_secret_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    own_app_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    token_expires_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    scopes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    last_validated_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    paused_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    paused_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    max_feed_por_dia = table.Column<int>(type: "int", nullable: false),
                    max_historias_por_dia = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("pk_marketing_meta_connections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "meta_app_configs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    app_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    app_secret_encrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    login_config_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    graph_version = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_meta_app_configs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_meta_connections_tenant_id_page_id",
                table: "marketing_meta_connections",
                columns: new[] { "tenant_id", "page_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marketing_meta_connections");

            migrationBuilder.DropTable(
                name: "meta_app_configs");

            migrationBuilder.DropColumn(
                name: "formato",
                table: "marketing_publications");

            migrationBuilder.DropColumn(
                name: "meta_connection_id",
                table: "marketing_publications");

            migrationBuilder.DropColumn(
                name: "permalink",
                table: "marketing_publications");
        }
    }
}
