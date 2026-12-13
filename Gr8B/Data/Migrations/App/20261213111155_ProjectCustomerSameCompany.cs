using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProjectCustomerSameCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjTable_CustTable",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_DataAreaId_CustId",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "CustId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProjTable_CustTable",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjTable_CustTable",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropIndex(
                name: "IX_ProjTable_DataAreaId_CustId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjTable_CustTable",
                schema: "erp",
                table: "ProjTable",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");
        }
    }
}
