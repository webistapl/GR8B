using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class AuditAccountSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedByAccountId",
                schema: "erp",
                table: "CrmActivityTable",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedByAccountId",
                schema: "erp",
                table: "CrmActivityTable",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedByAccountId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "ModifiedByAccountId",
                schema: "erp",
                table: "CrmActivityTable");
        }
    }
}
