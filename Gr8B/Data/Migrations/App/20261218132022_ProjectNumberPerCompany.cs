using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProjectNumberPerCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjTable_ProjId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.CreateIndex(
                name: "UQ_ProjTable_Company_ProjId",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "ProjId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_ProjTable_Company_ProjId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjId",
                schema: "erp",
                table: "ProjTable",
                column: "ProjId",
                unique: true);
        }
    }
}
