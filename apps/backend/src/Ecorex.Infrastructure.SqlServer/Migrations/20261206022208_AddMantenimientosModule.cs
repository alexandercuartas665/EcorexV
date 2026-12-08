using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMantenimientosModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mtto_bloques",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ambito = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("pk_mtto_bloques", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "mtto_tipos_equipo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ilustracion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    frecuencia_dias = table.Column<int>(type: "int", nullable: true),
                    marcas_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    orden = table.Column<int>(type: "int", nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("pk_mtto_tipos_equipo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "mtto_campos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    bloque_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    field_key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    label = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    options_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    unidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    required = table.Column<bool>(type: "bit", nullable: false),
                    show_in_filter = table.Column<bool>(type: "bit", nullable: false),
                    show_in_grid = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    orden = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_campos", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_campos_mtto_bloques_bloque_id",
                        column: x => x.bloque_id,
                        principalTable: "mtto_bloques",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mtto_equipos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    tipo_equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    sede = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ubicacion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    marca = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    modelo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    serial = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    criticidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    responsable_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    fecha_instalacion = table.Column<DateOnly>(type: "date", nullable: true),
                    notas = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    marca_color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("pk_mtto_equipos", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_equipos_mtto_tipos_equipo_tipo_equipo_id",
                        column: x => x.tipo_equipo_id,
                        principalTable: "mtto_tipos_equipo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mtto_equipos_terceros_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "terceros",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mtto_tipo_secciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tipo_equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    bloque_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_tipo_secciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_tipo_secciones_mtto_bloques_bloque_id",
                        column: x => x.bloque_id,
                        principalTable: "mtto_bloques",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mtto_tipo_secciones_mtto_tipos_equipo_tipo_equipo_id",
                        column: x => x.tipo_equipo_id,
                        principalTable: "mtto_tipos_equipo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mtto_equipo_filas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    bloque_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    valores_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_equipo_filas", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_equipo_filas_mtto_bloques_bloque_id",
                        column: x => x.bloque_id,
                        principalTable: "mtto_bloques",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mtto_equipo_filas_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mtto_equipo_valores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    campo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mtto_equipo_valores", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_equipo_valores_mtto_campos_campo_id",
                        column: x => x.campo_id,
                        principalTable: "mtto_campos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_mtto_equipo_valores_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mtto_intervenciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    equipo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    tecnico_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tecnico_nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    horas = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    task_number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("pk_mtto_intervenciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_mtto_intervenciones_mtto_equipos_equipo_id",
                        column: x => x.equipo_id,
                        principalTable: "mtto_equipos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_bloques_tenant_id_ambito",
                table: "mtto_bloques",
                columns: new[] { "tenant_id", "ambito" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_campos_bloque_id",
                table: "mtto_campos",
                column: "bloque_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_campos_tenant_id_bloque_id_field_key",
                table: "mtto_campos",
                columns: new[] { "tenant_id", "bloque_id", "field_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_filas_bloque_id",
                table: "mtto_equipo_filas",
                column: "bloque_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_filas_equipo_id",
                table: "mtto_equipo_filas",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_filas_tenant_id_equipo_id_bloque_id_orden",
                table: "mtto_equipo_filas",
                columns: new[] { "tenant_id", "equipo_id", "bloque_id", "orden" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_valores_campo_id",
                table: "mtto_equipo_valores",
                column: "campo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_valores_equipo_id",
                table: "mtto_equipo_valores",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_valores_tenant_id_campo_id",
                table: "mtto_equipo_valores",
                columns: new[] { "tenant_id", "campo_id" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipo_valores_tenant_id_equipo_id_campo_id",
                table: "mtto_equipo_valores",
                columns: new[] { "tenant_id", "equipo_id", "campo_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipos_cliente_id",
                table: "mtto_equipos",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipos_tenant_id_cliente_id",
                table: "mtto_equipos",
                columns: new[] { "tenant_id", "cliente_id" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipos_tenant_id_codigo",
                table: "mtto_equipos",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipos_tenant_id_tipo_equipo_id",
                table: "mtto_equipos",
                columns: new[] { "tenant_id", "tipo_equipo_id" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_equipos_tipo_equipo_id",
                table: "mtto_equipos",
                column: "tipo_equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_intervenciones_equipo_id",
                table: "mtto_intervenciones",
                column: "equipo_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_intervenciones_tenant_id_equipo_id_fecha",
                table: "mtto_intervenciones",
                columns: new[] { "tenant_id", "equipo_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_tipo_secciones_bloque_id",
                table: "mtto_tipo_secciones",
                column: "bloque_id");

            migrationBuilder.CreateIndex(
                name: "ix_mtto_tipo_secciones_tenant_id_bloque_id",
                table: "mtto_tipo_secciones",
                columns: new[] { "tenant_id", "bloque_id" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_tipo_secciones_tipo_equipo_id_orden",
                table: "mtto_tipo_secciones",
                columns: new[] { "tipo_equipo_id", "orden" });

            migrationBuilder.CreateIndex(
                name: "ix_mtto_tipos_equipo_tenant_id_orden",
                table: "mtto_tipos_equipo",
                columns: new[] { "tenant_id", "orden" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mtto_equipo_filas");

            migrationBuilder.DropTable(
                name: "mtto_equipo_valores");

            migrationBuilder.DropTable(
                name: "mtto_intervenciones");

            migrationBuilder.DropTable(
                name: "mtto_tipo_secciones");

            migrationBuilder.DropTable(
                name: "mtto_campos");

            migrationBuilder.DropTable(
                name: "mtto_equipos");

            migrationBuilder.DropTable(
                name: "mtto_bloques");

            migrationBuilder.DropTable(
                name: "mtto_tipos_equipo");
        }
    }
}
