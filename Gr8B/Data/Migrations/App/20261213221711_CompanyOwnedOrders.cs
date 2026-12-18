using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class CompanyOwnedOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_Customer",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_ProjTable",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_CustId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_ProjId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesOrder",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_DataAreaId_CustId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "CustId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_DataAreaId_ProjId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "ProjId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrder_Company_SalesOrderId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "SalesOrderId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_Company",
                schema: "erp",
                table: "SalesOrder",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_Customer",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_ProjTable",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "ProjId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_Company",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_Customer",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_ProjTable",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_DataAreaId_CustId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_DataAreaId_ProjId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "UQ_SalesOrder_Company_SalesOrderId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CustId",
                schema: "erp",
                table: "SalesOrder",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_ProjId",
                schema: "erp",
                table: "SalesOrder",
                column: "ProjId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_Customer",
                schema: "erp",
                table: "SalesOrder",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_ProjTable",
                schema: "erp",
                table: "SalesOrder",
                column: "ProjId",
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumn: "RecId");
        }
    }
}
