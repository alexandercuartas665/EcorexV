using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoricoGranVolumen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tipo",
                table: "data_containers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.CreateTable(
                name: "historico_cargas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ruta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    equipo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    mapeo_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    revision_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    desde = table.Column<DateOnly>(type: "date", nullable: true),
                    hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    partes_total = table.Column<int>(type: "int", nullable: false),
                    partes_listas = table.Column<int>(type: "int", nullable: false),
                    leidos = table.Column<long>(type: "bigint", nullable: false),
                    nuevos = table.Column<long>(type: "bigint", nullable: false),
                    corregidos = table.Column<long>(type: "bigint", nullable: false),
                    repetidos = table.Column<long>(type: "bigint", nullable: false),
                    rechazados = table.Column<long>(type: "bigint", nullable: false),
                    fuera = table.Column<long>(type: "bigint", nullable: false),
                    eliminados = table.Column<long>(type: "bigint", nullable: false),
                    choques = table.Column<long>(type: "bigint", nullable: false),
                    detalle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    latido_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    terminada_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_cargas", x => x.id);
                    table.ForeignKey(
                        name: "fk_historico_cargas_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_contenedores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    columnas_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tope = table.Column<long>(type: "bigint", nullable: false),
                    registros = table.Column<long>(type: "bigint", nullable: false),
                    desde = table.Column<DateOnly>(type: "date", nullable: true),
                    hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_contenedores", x => x.id);
                    table.ForeignKey(
                        name: "fk_historico_contenedores_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_registros",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    clave = table.Column<byte[]>(type: "varbinary(16)", maxLength: 16, nullable: false),
                    documento = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    bodega = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    precio = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    cliente = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    proveedor = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    dias_entrega = table.Column<int>(type: "int", nullable: true),
                    extras_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    carga_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_registros", x => x.id);
                    table.ForeignKey(
                        name: "fk_historico_registros_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_historico_cargas_container_id",
                table: "historico_cargas",
                column: "container_id");

            migrationBuilder.CreateIndex(
                name: "ix_historico_cargas_estado_equipo",
                table: "historico_cargas",
                columns: new[] { "estado", "equipo" });

            migrationBuilder.CreateIndex(
                name: "ix_historico_cargas_tenant_id_container_id_created_at",
                table: "historico_cargas",
                columns: new[] { "tenant_id", "container_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_historico_contenedores_container_id",
                table: "historico_contenedores",
                column: "container_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_historico_contenedores_tenant_id",
                table: "historico_contenedores",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_historico_registros_container_id_articulo_fecha",
                table: "historico_registros",
                columns: new[] { "container_id", "articulo", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_historico_registros_clave_container_id",
                table: "historico_registros",
                columns: new[] { "clave", "container_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_historico_registros_container_id_fecha",
                table: "historico_registros",
                columns: new[] { "container_id", "fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historico_cargas");

            migrationBuilder.DropTable(
                name: "historico_contenedores");

            migrationBuilder.DropTable(
                name: "historico_registros");

            migrationBuilder.DropColumn(
                name: "tipo",
                table: "data_containers");
        }
    }
}
