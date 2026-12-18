using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class QuotationConversion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "SourceQuotationVersionLineRecId",
                schema: "erp",
                table: "SalesOrderLine",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SourceQuotationRecId",
                schema: "erp",
                table: "SalesOrder",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SourceQuotationVersionRecId",
                schema: "erp",
                table: "SalesOrder",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SourceQuotationVersionLineRecId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "SourceQuotationVersionLineRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_DataAreaId_SourceQuotationRecId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "SourceQuotationRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_DataAreaId_SourceQuotationVersionRecId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "SourceQuotationVersionRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrder_SourceQuotation",
                schema: "erp",
                table: "SalesOrder",
                column: "SourceQuotationRecId",
                unique: true,
                filter: "\"SourceQuotationRecId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesOrder_QuotationSource",
                schema: "erp",
                table: "SalesOrder",
                sql: "(\"SourceQuotationRecId\" IS NULL) = (\"SourceQuotationVersionRecId\" IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_SourceQuotation",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "SourceQuotationRecId" },
                principalSchema: "erp",
                principalTable: "SalesQuotationTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrder_SourceQuotationVersion",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "SourceQuotationVersionRecId" },
                principalSchema: "erp",
                principalTable: "SalesQuotationVersion",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrderLine_SourceQuotationVersionLine",
                schema: "erp",
                table: "SalesOrderLine",
                column: "SourceQuotationVersionLineRecId",
                principalSchema: "erp",
                principalTable: "SalesQuotationVersionLine",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_SourceQuotation",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrder_SourceQuotationVersion",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrderLine_SourceQuotationVersionLine",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrderLine_SourceQuotationVersionLineRecId",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_DataAreaId_SourceQuotationRecId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_DataAreaId_SourceQuotationVersionRecId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropIndex(
                name: "UQ_SalesOrder_SourceQuotation",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesOrder_QuotationSource",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "SourceQuotationVersionLineRecId",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropColumn(
                name: "SourceQuotationRecId",
                schema: "erp",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "SourceQuotationVersionRecId",
                schema: "erp",
                table: "SalesOrder");
        }
    }
}
