using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProductionHeaderCompanyKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrder_Item",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionTemplate_Item",
                schema: "erp",
                table: "ProductionTemplate");

            migrationBuilder.DropIndex(
                name: "IX_ProductionTemplate_ItemId",
                schema: "erp",
                table: "ProductionTemplate");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrder_ItemId",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_DataAreaId_ItemId",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "ItemId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrder_Item",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "ItemId" },
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionTemplate_Item",
                schema: "erp",
                table: "ProductionTemplate",
                columns: new[] { "DataAreaId", "ItemId" },
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrder_Item",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionTemplate_Item",
                schema: "erp",
                table: "ProductionTemplate");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrder_DataAreaId_ItemId",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTemplate_ItemId",
                schema: "erp",
                table: "ProductionTemplate",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_ItemId",
                schema: "erp",
                table: "ProductionOrder",
                column: "ItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrder_Item",
                schema: "erp",
                table: "ProductionOrder",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionTemplate_Item",
                schema: "erp",
                table: "ProductionTemplate",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
