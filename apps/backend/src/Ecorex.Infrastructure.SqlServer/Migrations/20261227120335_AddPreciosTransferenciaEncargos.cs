using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPreciosTransferenciaEncargos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pt_clientes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tercero_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    actividad = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    admin_nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    admin_correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_clientes", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_clientes_terceros_tercero_id",
                        column: x => x.tercero_id,
                        principalTable: "terceros",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cliente_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    anio_gravable = table.Column<int>(type: "int", nullable: false),
                    numero_correccion = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    patrimonio = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    ingresos = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    grupo_multinacional = table.Column<bool>(type: "bit", nullable: false),
                    rol_cbc = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ingresos_consolidados = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    matriz = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    tipos_documentados = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    calculado_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    gerente_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    socio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    documentador_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    calidad_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargos_pt_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "pt_clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargos_tenant_users_calidad_id",
                        column: x => x.calidad_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargos_tenant_users_documentador_id",
                        column: x => x.documentador_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargos_tenant_users_gerente_id",
                        column: x => x.gerente_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargos_tenant_users_socio_id",
                        column: x => x.socio_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_bitacora",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    rol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    texto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_bitacora", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_bitacora_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_obligaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    obligacion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    exigida = table.Column<bool>(type: "bit", nullable: false),
                    contratada = table.Column<bool>(type: "bit", nullable: false),
                    presenta = table.Column<bool>(type: "bit", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    regla = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    cifra = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    fuente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    vence = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_obligaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_obligaciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_programaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    obligacion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    dias_antes = table.Column<int>(type: "int", nullable: false),
                    responsable_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    activa = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_programaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_programaciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pt_encargo_programaciones_tenant_users_responsable_id",
                        column: x => x.responsable_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_vinculados",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    pais = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tipo_vinculacion = table.Column<int>(type: "int", nullable: false),
                    tax_id = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ciudad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    unido_a_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("pk_pt_encargo_vinculados", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_vinculados_pt_encargo_vinculados_unido_a_id",
                        column: x => x.unido_a_id,
                        principalTable: "pt_encargo_vinculados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargo_vinculados_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_encargo_operaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vinculado_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    monto = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    principal = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: true),
                    tasa = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    metodo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    pli = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    deducible = table.Column<bool>(type: "bit", nullable: true),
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
                    table.PrimaryKey("pk_pt_encargo_operaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_operaciones_pt_encargo_vinculados_vinculado_id",
                        column: x => x.vinculado_id,
                        principalTable: "pt_encargo_vinculados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pt_encargo_operaciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_vinculado_direcciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vinculado_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    fuente = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_vinculado_direcciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_vinculado_direcciones_pt_encargo_vinculados_vinculado_id",
                        column: x => x.vinculado_id,
                        principalTable: "pt_encargo_vinculados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_clientes_tenant_id_nit",
                table: "pt_clientes",
                columns: new[] { "tenant_id", "nit" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_clientes_tenant_id_tercero_id",
                table: "pt_clientes",
                columns: new[] { "tenant_id", "tercero_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_clientes_tercero_id",
                table: "pt_clientes",
                column: "tercero_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_bitacora_encargo_id_fecha",
                table: "pt_encargo_bitacora",
                columns: new[] { "encargo_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_obligaciones_encargo_id_obligacion",
                table: "pt_encargo_obligaciones",
                columns: new[] { "encargo_id", "obligacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_operaciones_encargo_id_orden",
                table: "pt_encargo_operaciones",
                columns: new[] { "encargo_id", "orden" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_operaciones_vinculado_id",
                table: "pt_encargo_operaciones",
                column: "vinculado_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_programaciones_encargo_id_obligacion",
                table: "pt_encargo_programaciones",
                columns: new[] { "encargo_id", "obligacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_programaciones_responsable_id",
                table: "pt_encargo_programaciones",
                column: "responsable_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_vinculados_encargo_id_orden",
                table: "pt_encargo_vinculados",
                columns: new[] { "encargo_id", "orden" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_vinculados_unido_a_id",
                table: "pt_encargo_vinculados",
                column: "unido_a_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_calidad_id",
                table: "pt_encargos",
                column: "calidad_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_cliente_id",
                table: "pt_encargos",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_documentador_id",
                table: "pt_encargos",
                column: "documentador_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_gerente_id",
                table: "pt_encargos",
                column: "gerente_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_socio_id",
                table: "pt_encargos",
                column: "socio_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_tenant_id_cliente_id_anio_gravable_numero_correccion",
                table: "pt_encargos",
                columns: new[] { "tenant_id", "cliente_id", "anio_gravable", "numero_correccion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_tenant_id_codigo",
                table: "pt_encargos",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_vinculado_direcciones_vinculado_id",
                table: "pt_vinculado_direcciones",
                column: "vinculado_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_encargo_bitacora");

            migrationBuilder.DropTable(
                name: "pt_encargo_obligaciones");

            migrationBuilder.DropTable(
                name: "pt_encargo_operaciones");

            migrationBuilder.DropTable(
                name: "pt_encargo_programaciones");

            migrationBuilder.DropTable(
                name: "pt_vinculado_direcciones");

            migrationBuilder.DropTable(
                name: "pt_encargo_vinculados");

            migrationBuilder.DropTable(
                name: "pt_encargos");

            migrationBuilder.DropTable(
                name: "pt_clientes");
        }
    }
}
