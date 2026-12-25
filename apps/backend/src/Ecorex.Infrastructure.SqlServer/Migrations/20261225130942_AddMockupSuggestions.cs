using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMockupSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allow_suggestions",
                table: "mockup_share_links",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "suggestions_notify_user_id",
                table: "mockup_share_links",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "mockup_suggestions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    mockup_share_link_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    mockup_project_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    author_name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    page_file = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    page_title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    selector = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    element_tag = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    element_text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    viewport = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    version_number = table.Column<int>(type: "int", nullable: true),
                    capture_file_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    decided_by_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    task_item_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mockup_suggestions", x => x.id);
                    table.ForeignKey(
                        name: "fk_mockup_suggestions_mockup_projects_mockup_project_id",
                        column: x => x.mockup_project_id,
                        principalTable: "mockup_projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mockup_suggestions_mockup_share_links_mockup_share_link_id",
                        column: x => x.mockup_share_link_id,
                        principalTable: "mockup_share_links",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mockup_suggestions_task_items_task_item_id",
                        column: x => x.task_item_id,
                        principalTable: "task_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mockup_suggestions_mockup_project_id",
                table: "mockup_suggestions",
                column: "mockup_project_id");

            migrationBuilder.CreateIndex(
                name: "ix_mockup_suggestions_mockup_share_link_id_created_at",
                table: "mockup_suggestions",
                columns: new[] { "mockup_share_link_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_mockup_suggestions_task_item_id",
                table: "mockup_suggestions",
                column: "task_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_mockup_suggestions_tenant_id_mockup_project_id_status",
                table: "mockup_suggestions",
                columns: new[] { "tenant_id", "mockup_project_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mockup_suggestions");

            migrationBuilder.DropColumn(
                name: "allow_suggestions",
                table: "mockup_share_links");

            migrationBuilder.DropColumn(
                name: "suggestions_notify_user_id",
                table: "mockup_share_links");
        }
    }
}
