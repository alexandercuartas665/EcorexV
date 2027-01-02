using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPtActivacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "activado_en",
                table: "pt_encargos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "activado_por",
                table: "pt_encargos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "limite_insumos",
                table: "pt_encargos",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "disparada_en",
                table: "pt_encargo_programaciones",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "le_tocaba",
                table: "pt_encargo_programaciones",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_omision",
                table: "pt_encargo_programaciones",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "omitida_en",
                table: "pt_encargo_programaciones",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "omitida_por",
                table: "pt_encargo_programaciones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "por_revisar_en",
                table: "pt_encargo_programaciones",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reservada_en",
                table: "pt_encargo_programaciones",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "task_item_id",
                table: "pt_encargo_programaciones",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "task_number",
                table: "pt_encargo_programaciones",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_cargos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    rol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    org_unit_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_cargos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_cargos_org_units_org_unit_id",
                        column: x => x.org_unit_id,
                        principalTable: "org_units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_conceptos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    clave = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    subcategoria_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_conceptos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_conceptos_actividad_subcategorias_subcategoria_id",
                        column: x => x.subcategoria_id,
                        principalTable: "actividad_subcategorias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_avisos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    referencia = table.Column<DateOnly>(type: "date", nullable: false),
                    dias = table.Column<int>(type: "int", nullable: false),
                    enviado_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    task_item_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    task_number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_avisos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_avisos_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_limites",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    anterior = table.Column<DateOnly>(type: "date", nullable: true),
                    nueva = table.Column<DateOnly>(type: "date", nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    user_nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_limites", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_limites_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_programaciones_task_item_id",
                table: "pt_encargo_programaciones",
                column: "task_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_cargos_org_unit_id",
                table: "pt_cargos",
                column: "org_unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_cargos_tenant_id_rol",
                table: "pt_cargos",
                columns: new[] { "tenant_id", "rol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_conceptos_subcategoria_id",
                table: "pt_conceptos",
                column: "subcategoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_conceptos_tenant_id_clave",
                table: "pt_conceptos",
                columns: new[] { "tenant_id", "clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_avisos_encargo_id_tipo_referencia_dias",
                table: "pt_encargo_avisos",
                columns: new[] { "encargo_id", "tipo", "referencia", "dias" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_limites_encargo_id_fecha",
                table: "pt_encargo_limites",
                columns: new[] { "encargo_id", "fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_cargos");

            migrationBuilder.DropTable(
                name: "pt_conceptos");

            migrationBuilder.DropTable(
                name: "pt_encargo_avisos");

            migrationBuilder.DropTable(
                name: "pt_encargo_limites");

            migrationBuilder.DropIndex(
                name: "ix_pt_encargo_programaciones_task_item_id",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "activado_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "activado_por",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "limite_insumos",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "disparada_en",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "le_tocaba",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "motivo_omision",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "omitida_en",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "omitida_por",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "por_revisar_en",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "reservada_en",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "task_item_id",
                table: "pt_encargo_programaciones");

            migrationBuilder.DropColumn(
                name: "task_number",
                table: "pt_encargo_programaciones");
        }
    }
}
