using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <summary>
    /// Funciones de conversion SEGURA del texto de las celdas de contenedor (adenda ADR-0194, v0.16.451): permiten
    /// filtrar y agregar fechas y numeros EN LA BD sobre todas las filas. Mal formado = NULL (fuera del filtro, no suma).
    /// Mapeadas en EcorexDbContext.ConfigureDbFunctions. Solo crea funciones: no toca datos.
    /// </summary>
    public partial class AddContainerValueFunctions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER FUNCTION dbo.ecorex_date_key(@value nvarchar(max))
RETURNS nvarchar(10)
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE WHEN LTRIM(@value) LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]%' THEN LEFT(LTRIM(@value), 10) END;
END");

            migrationBuilder.Sql(@"
CREATE OR ALTER FUNCTION dbo.ecorex_try_numeric(@value nvarchar(max))
RETURNS decimal(38,10)
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE WHEN LTRIM(RTRIM(@value)) LIKE N'%[0-9]%' AND LTRIM(RTRIM(@value)) NOT LIKE N'%[^0-9.+-]%'
                THEN TRY_CONVERT(decimal(38,10), LTRIM(RTRIM(@value))) END;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.ecorex_try_numeric;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.ecorex_date_key;");
        }
    }
}
