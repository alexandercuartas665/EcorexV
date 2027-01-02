using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtFormularios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pt_accesos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    vence_el = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_accesos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_accesos_pt_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "pt_clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_accesos_tenant_users_tenant_user_id",
                        column: x => x.tenant_user_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_archivos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    version_archivo = table.Column<int>(type: "integer", nullable: false),
                    formulario = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    campo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    nombre = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    stored_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por_nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    del_cliente = table.Column<bool>(type: "boolean", nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_archivos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_archivos_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_compuerta_eventos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    compuerta = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    accion = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    nota = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_compuerta_eventos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_compuerta_eventos_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_formularios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clave = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motivo_no_aplica = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    aplica_manual = table.Column<bool>(type: "boolean", nullable: false),
                    datos_json = table.Column<string>(type: "jsonb", nullable: false),
                    guardado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    enviado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    enviado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    aceptado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    aceptado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    correccion_desde = table.Column<DateOnly>(type: "date", nullable: true),
                    ultima_devolucion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    campos_abiertos = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    campos_cambiados = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_formularios", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_formularios_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_acceso_formularios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    acceso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    formulario = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_acceso_formularios", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_acceso_formularios_pt_accesos_acceso_id",
                        column: x => x.acceso_id,
                        principalTable: "pt_accesos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pt_acceso_formularios_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_brechas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formulario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decidida_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    decidida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    motivo_decision = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("pk_pt_brechas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_brechas_pt_formularios_formulario_id",
                        column: x => x.formulario_id,
                        principalTable: "pt_formularios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_formulario_observaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formulario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    texto = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    huella_valor = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    respuesta = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    respondida_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    respondida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sin_cambio = table.Column<bool>(type: "boolean", nullable: false),
                    cerrada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cerrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_formulario_observaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_formulario_observaciones_pt_formularios_formulario_id",
                        column: x => x.formulario_id,
                        principalTable: "pt_formularios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_formulario_versiones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formulario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    motivo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    datos_json = table.Column<string>(type: "jsonb", nullable: false),
                    brechas_json = table.Column<string>(type: "jsonb", nullable: false),
                    nota = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    user_nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_formulario_versiones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_formulario_versiones_pt_formularios_formulario_id",
                        column: x => x.formulario_id,
                        principalTable: "pt_formularios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_acceso_formularios_acceso_id_encargo_id_formulario",
                table: "pt_acceso_formularios",
                columns: new[] { "acceso_id", "encargo_id", "formulario" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_acceso_formularios_encargo_id",
                table: "pt_acceso_formularios",
                column: "encargo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_accesos_cliente_id",
                table: "pt_accesos",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_accesos_tenant_user_id_cliente_id",
                table: "pt_accesos",
                columns: new[] { "tenant_user_id", "cliente_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_archivos_encargo_id_numero_version_archivo",
                table: "pt_archivos",
                columns: new[] { "encargo_id", "numero", "version_archivo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_brechas_formulario_id_campo",
                table: "pt_brechas",
                columns: new[] { "formulario_id", "campo" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_compuerta_eventos_encargo_id_compuerta_orden",
                table: "pt_compuerta_eventos",
                columns: new[] { "encargo_id", "compuerta", "orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_formulario_observaciones_formulario_id_campo",
                table: "pt_formulario_observaciones",
                columns: new[] { "formulario_id", "campo" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_formulario_versiones_formulario_id_numero",
                table: "pt_formulario_versiones",
                columns: new[] { "formulario_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_formularios_encargo_id_clave",
                table: "pt_formularios",
                columns: new[] { "encargo_id", "clave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_acceso_formularios");

            migrationBuilder.DropTable(
                name: "pt_archivos");

            migrationBuilder.DropTable(
                name: "pt_brechas");

            migrationBuilder.DropTable(
                name: "pt_compuerta_eventos");

            migrationBuilder.DropTable(
                name: "pt_formulario_observaciones");

            migrationBuilder.DropTable(
                name: "pt_formulario_versiones");

            migrationBuilder.DropTable(
                name: "pt_accesos");

            migrationBuilder.DropTable(
                name: "pt_formularios");
        }
    }
}
