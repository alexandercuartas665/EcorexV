using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtSuplencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pt_suplencias",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    de_id = table.Column<Guid>(type: "uuid", nullable: false),
                    suplente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    desde = table.Column<DateOnly>(type: "date", nullable: false),
                    hasta = table.Column<DateOnly>(type: "date", nullable: false),
                    motivo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    registrada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    registrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revocada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    revocada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_suplencias", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_suplencias_tenant_users_de_id",
                        column: x => x.de_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_suplencias_tenant_users_suplente_id",
                        column: x => x.suplente_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_suplencias_de_id",
                table: "pt_suplencias",
                column: "de_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_suplencias_suplente_id",
                table: "pt_suplencias",
                column: "suplente_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_suplencias_tenant_id_de_id_desde",
                table: "pt_suplencias",
                columns: new[] { "tenant_id", "de_id", "desde" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_suplencias");
        }
    }
}
