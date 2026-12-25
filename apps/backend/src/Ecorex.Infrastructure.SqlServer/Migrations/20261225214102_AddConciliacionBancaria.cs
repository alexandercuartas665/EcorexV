using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddConciliacionBancaria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cban_ajustes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    dias_cheque_vencido = table.Column<int>(type: "int", nullable: false),
                    dias_consignacion_sin_dueno = table.Column<int>(type: "int", nullable: false),
                    gmf50 = table.Column<bool>(type: "bit", nullable: false),
                    cuenta_gmf_no_deducible = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    consecutivo = table.Column<int>(type: "int", nullable: false),
                    consecutivo_comprobante = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_ajustes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_campos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    field_key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    label = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    options_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    orden = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_campos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_clases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cuenta_contable = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nombre_cuenta = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    orden = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_clases", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_cuentas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    banco = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    numero = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cuenta_contable = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    centro_costo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    nit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    plantilla_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    responsable_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    revisor_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    aprobador_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    pide_aprobacion = table.Column<bool>(type: "bit", nullable: false),
                    activa = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("pk_cban_cuentas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_plantillas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    separador_decimal = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    columnas_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    invertir_signo = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_plantillas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_reglas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    activa = table.Column<bool>(type: "bit", nullable: false),
                    dias = table.Column<int>(type: "int", nullable: false),
                    tolerancia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    limite = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_reglas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cban_conciliaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cuenta_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    periodo = table.Column<DateOnly>(type: "date", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    estado_antes_de_suspender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    saldo_inicial_banco = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    saldo_inicial_libros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    saldo_final_banco = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    saldo_final_libros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    saldo_libros_ajustado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    saldo_libros_pesos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    es_primer_mes = table.Column<bool>(type: "bit", nullable: false),
                    tiene_saldos_iniciales = table.Column<bool>(type: "bit", nullable: false),
                    responsable_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    revisor_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    revisada_por_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    aprobada_por_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    manos_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    vence = table.Column<DateOnly>(type: "date", nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    en_pausa_por = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    revision = table.Column<int>(type: "int", nullable: false),
                    cerrada_el = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    consecutivo_renglon = table.Column<int>(type: "int", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_conciliaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_conciliaciones_cban_cuentas_cuenta_id",
                        column: x => x.cuenta_id,
                        principalTable: "cban_cuentas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cban_archivos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    lado = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    movimientos = table.Column<int>(type: "int", nullable: false),
                    tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_archivos", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_archivos_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_bitacoras",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renglon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    comprobante_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    texto = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_bitacoras", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_bitacoras_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_comprobantes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    concepto = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    numero_erp = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    reversa_de_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    decide_renglon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_comprobantes", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_comprobantes_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_renglones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    numero = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    regla = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    clase_codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    tercero = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    nit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    comprobante_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    observacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    partes_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    campos_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    marca_color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    de_mes_anterior = table.Column<bool>(type: "bit", nullable: false),
                    decision = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    esperar_hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_renglones", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_renglones_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_tasas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    valor = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_tasas", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_tasas_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_comprobante_lineas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comprobante_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    cuenta_contable = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nombre_cuenta = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    tercero = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    nit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    debito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    credito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_comprobante_lineas", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_comprobante_lineas_cban_comprobantes_comprobante_id",
                        column: x => x.comprobante_id,
                        principalTable: "cban_comprobantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cban_movimientos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    conciliacion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renglon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    archivo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    lado = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    tipo_comprobante = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    comprobante = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    tercero = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    nit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    de_mes_anterior = table.Column<bool>(type: "bit", nullable: false),
                    origen_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cban_movimientos", x => x.id);
                    table.ForeignKey(
                        name: "fk_cban_movimientos_cban_conciliaciones_conciliacion_id",
                        column: x => x.conciliacion_id,
                        principalTable: "cban_conciliaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cban_movimientos_cban_renglones_renglon_id",
                        column: x => x.renglon_id,
                        principalTable: "cban_renglones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cban_ajustes_tenant_id",
                table: "cban_ajustes",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_archivos_conciliacion_id",
                table: "cban_archivos",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_archivos_tenant_id_conciliacion_id_huella",
                table: "cban_archivos",
                columns: new[] { "tenant_id", "conciliacion_id", "huella" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_bitacoras_conciliacion_id",
                table: "cban_bitacoras",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_bitacoras_tenant_id_conciliacion_id_fecha",
                table: "cban_bitacoras",
                columns: new[] { "tenant_id", "conciliacion_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_campos_tenant_id_field_key",
                table: "cban_campos",
                columns: new[] { "tenant_id", "field_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_clases_tenant_id_codigo",
                table: "cban_clases",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_comprobante_lineas_comprobante_id",
                table: "cban_comprobante_lineas",
                column: "comprobante_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_comprobante_lineas_tenant_id_comprobante_id",
                table: "cban_comprobante_lineas",
                columns: new[] { "tenant_id", "comprobante_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_comprobantes_conciliacion_id",
                table: "cban_comprobantes",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_comprobantes_tenant_id_codigo",
                table: "cban_comprobantes",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_conciliaciones_cuenta_id",
                table: "cban_conciliaciones",
                column: "cuenta_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_conciliaciones_tenant_id_codigo",
                table: "cban_conciliaciones",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_conciliaciones_tenant_id_cuenta_id_periodo",
                table: "cban_conciliaciones",
                columns: new[] { "tenant_id", "cuenta_id", "periodo" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_cuentas_tenant_id_cuenta_contable",
                table: "cban_cuentas",
                columns: new[] { "tenant_id", "cuenta_contable" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_movimientos_conciliacion_id",
                table: "cban_movimientos",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_movimientos_renglon_id",
                table: "cban_movimientos",
                column: "renglon_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_movimientos_tenant_id_conciliacion_id",
                table: "cban_movimientos",
                columns: new[] { "tenant_id", "conciliacion_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_plantillas_tenant_id_nombre",
                table: "cban_plantillas",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_reglas_tenant_id_codigo",
                table: "cban_reglas",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cban_renglones_conciliacion_id",
                table: "cban_renglones",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_renglones_tenant_id_clase_codigo",
                table: "cban_renglones",
                columns: new[] { "tenant_id", "clase_codigo" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_renglones_tenant_id_conciliacion_id_numero",
                table: "cban_renglones",
                columns: new[] { "tenant_id", "conciliacion_id", "numero" });

            migrationBuilder.CreateIndex(
                name: "ix_cban_tasas_conciliacion_id",
                table: "cban_tasas",
                column: "conciliacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_cban_tasas_tenant_id_conciliacion_id_fecha",
                table: "cban_tasas",
                columns: new[] { "tenant_id", "conciliacion_id", "fecha" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cban_ajustes");

            migrationBuilder.DropTable(
                name: "cban_archivos");

            migrationBuilder.DropTable(
                name: "cban_bitacoras");

            migrationBuilder.DropTable(
                name: "cban_campos");

            migrationBuilder.DropTable(
                name: "cban_clases");

            migrationBuilder.DropTable(
                name: "cban_comprobante_lineas");

            migrationBuilder.DropTable(
                name: "cban_movimientos");

            migrationBuilder.DropTable(
                name: "cban_plantillas");

            migrationBuilder.DropTable(
                name: "cban_reglas");

            migrationBuilder.DropTable(
                name: "cban_tasas");

            migrationBuilder.DropTable(
                name: "cban_comprobantes");

            migrationBuilder.DropTable(
                name: "cban_renglones");

            migrationBuilder.DropTable(
                name: "cban_conciliaciones");

            migrationBuilder.DropTable(
                name: "cban_cuentas");
        }
    }
}
