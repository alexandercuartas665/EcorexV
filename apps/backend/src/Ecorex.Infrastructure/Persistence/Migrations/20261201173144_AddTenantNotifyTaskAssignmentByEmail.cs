using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantNotifyTaskAssignmentByEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "notify_task_assignment_by_email",
                table: "tenants",
                type: "boolean",
                nullable: false,
                defaultValue: true); // filas existentes = true (comportamiento historico: si se envia correo)
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "notify_task_assignment_by_email",
                table: "tenants");
        }
    }
}
