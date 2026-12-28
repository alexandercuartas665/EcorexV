using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingAds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "marketing_ad_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad_account_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    moneda = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    zona_horaria = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    estado_cuenta = table.Column<int>(type: "integer", nullable: false),
                    tiene_medio_pago = table.Column<bool>(type: "boolean", nullable: false),
                    minimo_diario_minor = table.Column<long>(type: "bigint", nullable: true),
                    mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    access_token_encrypted = table.Column<string>(type: "text", nullable: true),
                    own_app_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    own_app_secret_encrypted = table.Column<string>(type: "text", nullable: true),
                    token_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    scopes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    last_validated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    meta_connection_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tope_diario_max = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    tope_mensual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    paused_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    paused_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by_tenant_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_ad_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "marketing_ad_campaigns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    publication_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad_account_ref_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    objetivo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    presupuesto_tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    presupuesto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    moneda = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    inicio_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fin_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    publico = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    external_campaign_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    external_ad_set_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    external_creative_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    external_ad_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    estado_meta = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    aprobada_por_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    aprobada_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    sincronizada_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by_tenant_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_ad_campaigns", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "marketing_ad_stats",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad_campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gasto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    gasto_mes = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    impresiones = table.Column<long>(type: "bigint", nullable: false),
                    alcance = table.Column<long>(type: "bigint", nullable: false),
                    clics = table.Column<long>(type: "bigint", nullable: false),
                    resultados = table.Column<long>(type: "bigint", nullable: false),
                    costo_por_resultado = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    actualizado_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    intento_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_ad_stats", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_ad_accounts_tenant_id_ad_account_id",
                table: "marketing_ad_accounts",
                columns: new[] { "tenant_id", "ad_account_id" });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_ad_campaigns_tenant_id_ad_account_ref_id",
                table: "marketing_ad_campaigns",
                columns: new[] { "tenant_id", "ad_account_ref_id" });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_ad_campaigns_tenant_id_estado",
                table: "marketing_ad_campaigns",
                columns: new[] { "tenant_id", "estado" });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_ad_campaigns_tenant_id_publication_id",
                table: "marketing_ad_campaigns",
                columns: new[] { "tenant_id", "publication_id" });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_ad_stats_ad_campaign_id",
                table: "marketing_ad_stats",
                column: "ad_campaign_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marketing_ad_accounts");

            migrationBuilder.DropTable(
                name: "marketing_ad_campaigns");

            migrationBuilder.DropTable(
                name: "marketing_ad_stats");
        }
    }
}
