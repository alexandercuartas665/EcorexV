using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactBulkImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "contact_bulk_imports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reemplazar = table.Column<bool>(type: "boolean", nullable: false),
                    permite_crear = table.Column<bool>(type: "boolean", nullable: false),
                    permite_actualizar = table.Column<bool>(type: "boolean", nullable: false),
                    columnas_json = table.Column<string>(type: "jsonb", nullable: true),
                    fijos_json = table.Column<string>(type: "jsonb", nullable: true),
                    archivo = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    total = table.Column<int>(type: "integer", nullable: false),
                    procesadas = table.Column<int>(type: "integer", nullable: false),
                    resumen_json = table.Column<string>(type: "jsonb", nullable: true),
                    detalle = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    platform_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subida_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    confirmada_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    terminada_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    apartada_hasta = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    intentos = table.Column<int>(type: "integer", nullable: false),
                    sin_detalle = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_bulk_imports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "contact_bulk_import_rows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    carga_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fila = table.Column<int>(type: "integer", nullable: false),
                    datos_json = table.Column<string>(type: "jsonb", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    accion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tercero_id = table.Column<Guid>(type: "uuid", nullable: true),
                    mensaje = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    aviso = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    antes_json = table.Column<string>(type: "jsonb", nullable: true),
                    despues_json = table.Column<string>(type: "jsonb", nullable: true),
                    aplicada = table.Column<bool>(type: "boolean", nullable: false),
                    deshecha = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_bulk_import_rows", x => x.id);
                    table.ForeignKey(
                        name: "fk_contact_bulk_import_rows_contact_bulk_imports_carga_id",
                        column: x => x.carga_id,
                        principalTable: "contact_bulk_imports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contact_bulk_import_rows_carga_id_fila",
                table: "contact_bulk_import_rows",
                columns: new[] { "carga_id", "fila" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contact_bulk_import_rows_tenant_id_tercero_id",
                table: "contact_bulk_import_rows",
                columns: new[] { "tenant_id", "tercero_id" });

            migrationBuilder.CreateIndex(
                name: "ix_contact_bulk_imports_estado",
                table: "contact_bulk_imports",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_contact_bulk_imports_tenant_id_created_at",
                table: "contact_bulk_imports",
                columns: new[] { "tenant_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contact_bulk_import_rows");

            migrationBuilder.DropTable(
                name: "contact_bulk_imports");
        }
    }
}
