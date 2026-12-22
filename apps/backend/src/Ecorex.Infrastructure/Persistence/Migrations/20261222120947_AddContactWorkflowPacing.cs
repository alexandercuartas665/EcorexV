using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactWorkflowPacing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "daily_cap",
                table: "contact_workflow_steps",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "repeat_after_days",
                table: "contact_workflow_steps",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "repeat_mode",
                table: "contact_workflow_steps",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Daily");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "daily_cap",
                table: "contact_workflow_steps");

            migrationBuilder.DropColumn(
                name: "repeat_after_days",
                table: "contact_workflow_steps");

            migrationBuilder.DropColumn(
                name: "repeat_mode",
                table: "contact_workflow_steps");
        }
    }
}
