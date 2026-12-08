using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMttoActividadCerradaEn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cerrada_en",
                table: "mtto_actividades",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_mtto_actividades_tenant_id_cerrada_en",
                table: "mtto_actividades",
                columns: new[] { "tenant_id", "cerrada_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_mtto_actividades_tenant_id_cerrada_en",
                table: "mtto_actividades");

            migrationBuilder.DropColumn(
                name: "cerrada_en",
                table: "mtto_actividades");
        }
    }
}
