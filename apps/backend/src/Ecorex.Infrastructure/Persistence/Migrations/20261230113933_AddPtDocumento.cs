using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "aprueba_quien_escribe",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "biblioteca_version",
                table: "pt_encargos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "documento_huella",
                table: "pt_encargos",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "documento_verificado_en",
                table: "pt_encargos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "documento_verificado_por",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_biblioteca_versiones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    cambio = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    secciones_json = table.Column<string>(type: "jsonb", nullable: false),
                    preparada_por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    preparada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    preparada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decidida_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    decidida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    nota = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_biblioteca_versiones", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pt_documento_secciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    texto = table.Column<string>(type: "text", nullable: false),
                    datos_json = table.Column<string>(type: "jsonb", nullable: false),
                    escrita_por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_documento_secciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_documento_secciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_documento_textos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    seccion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    texto = table.Column<string>(type: "text", nullable: false),
                    accion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_documento_textos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_documento_textos_pt_documento_secciones_seccion_id",
                        column: x => x.seccion_id,
                        principalTable: "pt_documento_secciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_biblioteca_versiones_tenant_id_numero",
                table: "pt_biblioteca_versiones",
                columns: new[] { "tenant_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_documento_secciones_encargo_id_codigo",
                table: "pt_documento_secciones",
                columns: new[] { "encargo_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_documento_textos_seccion_id_numero",
                table: "pt_documento_textos",
                columns: new[] { "seccion_id", "numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_biblioteca_versiones");

            migrationBuilder.DropTable(
                name: "pt_documento_textos");

            migrationBuilder.DropTable(
                name: "pt_documento_secciones");

            migrationBuilder.DropColumn(
                name: "aprueba_quien_escribe",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "biblioteca_version",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "documento_huella",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "documento_verificado_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "documento_verificado_por",
                table: "pt_encargos");
        }
    }
}
