using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class AuditActorAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "ChangedBy",
                schema: "erp",
                table: "AuditLogs",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "ChangedByAccountId",
                schema: "erp",
                table: "AuditLogs",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ChangedByAccountId",
                schema: "erp",
                table: "AuditLogs",
                column: "ChangedByAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_ChangedByAccountId",
                schema: "erp",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "ChangedByAccountId",
                schema: "erp",
                table: "AuditLogs");

            migrationBuilder.AlterColumn<long>(
                name: "ChangedBy",
                schema: "erp",
                table: "AuditLogs",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }
    }
}
