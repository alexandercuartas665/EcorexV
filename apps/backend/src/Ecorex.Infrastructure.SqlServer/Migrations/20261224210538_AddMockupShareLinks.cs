using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMockupShareLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mockup_share_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    mockup_project_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    label = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    token_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    token_protected = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    password_hash = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    failed_attempts = table.Column<int>(type: "int", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    visit_count = table.Column<int>(type: "int", nullable: false),
                    last_visit_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_by_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mockup_share_links", x => x.id);
                    table.ForeignKey(
                        name: "fk_mockup_share_links_mockup_projects_mockup_project_id",
                        column: x => x.mockup_project_id,
                        principalTable: "mockup_projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mockup_share_links_mockup_project_id",
                table: "mockup_share_links",
                column: "mockup_project_id");

            migrationBuilder.CreateIndex(
                name: "ix_mockup_share_links_tenant_id_mockup_project_id",
                table: "mockup_share_links",
                columns: new[] { "tenant_id", "mockup_project_id" });

            migrationBuilder.CreateIndex(
                name: "ix_mockup_share_links_token_hash",
                table: "mockup_share_links",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mockup_share_links");
        }
    }
}
