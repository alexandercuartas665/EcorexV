using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <summary>
    /// Solo datos (mismo criterio que la migracion de PostgreSQL): agrega "Correo del contacto"
    /// (mod_publica.correo_contacto) despues de "Cargo" a cada empresa con el Directorio Modular sembrado.
    /// </summary>
    [DbContext(typeof(SqlServerEcorexDbContext))]
    [Migration("20261213120100_AddModularCorreoContacto")]
    public partial class AddModularCorreoContacto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE f
SET f.[sort_order] = f.[sort_order] + 1
FROM [tercero_field_definitions] f
JOIN [tercero_field_definitions] c
  ON c.[tenant_id] = f.[tenant_id] AND c.[ficha_key] = N'mod_publica' AND c.[field_key] = N'cargo'
WHERE f.[ficha_key] = N'mod_publica' AND f.[sort_order] > c.[sort_order]
  AND NOT EXISTS (SELECT 1 FROM [tercero_field_definitions] x
                  WHERE x.[tenant_id] = f.[tenant_id] AND x.[ficha_key] = N'mod_publica' AND x.[field_key] = N'correo_contacto');

INSERT INTO [tercero_field_definitions]
    ([id], [tenant_id], [ficha_key], [field_key], [label], [field_type], [options], [column], [sort_order], [description],
     [allow_multiple], [is_system], [show_in_filter], [read_only], [created_at])
SELECT NEWID(), p.[tenant_id], N'mod_publica', N'correo_contacto', N'Correo del contacto', N'Email', NULL, 2,
       COALESCE((SELECT TOP 1 c.[sort_order] + 1 FROM [tercero_field_definitions] c
                 WHERE c.[tenant_id] = p.[tenant_id] AND c.[ficha_key] = N'mod_publica' AND c.[field_key] = N'cargo'),
                p.[max_order] + 1),
       N'Correo de la persona; el de la empresa va en Correo electronico',
       0, 1, 0, 0, SYSDATETIMEOFFSET()
FROM (SELECT [tenant_id], MAX([sort_order]) AS [max_order] FROM [tercero_field_definitions]
      WHERE [ficha_key] = N'mod_publica' GROUP BY [tenant_id]) p
WHERE NOT EXISTS (SELECT 1 FROM [tercero_field_definitions] x
                  WHERE x.[tenant_id] = p.[tenant_id] AND x.[ficha_key] = N'mod_publica' AND x.[field_key] = N'correo_contacto');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
