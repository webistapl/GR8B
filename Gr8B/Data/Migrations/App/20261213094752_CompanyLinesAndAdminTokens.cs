using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class CompanyLinesAndAdminTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // xmin (tokeny wersji) to kolumny systemowe PostgreSQL i nie są tworzone migracją.
            // SalesQuotationLine.DataAreaId jest wymagane: migrację stosuje się na pustej tabeli pozycji (baza od zera).
            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationLine_SalesQuotation",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesQuotationLine",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesQuotationTable_DataAreaId_RecId",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_DataAreaId_QuotationId",
                schema: "erp",
                table: "SalesQuotationLine",
                columns: new[] { "DataAreaId", "QuotationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationLine_Company",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationLine_SalesQuotation",
                schema: "erp",
                table: "SalesQuotationLine",
                columns: new[] { "DataAreaId", "QuotationId" },
                principalSchema: "erp",
                principalTable: "SalesQuotationTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationLine_Company",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationLine_SalesQuotation",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesQuotationTable_DataAreaId_RecId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationLine_DataAreaId_QuotationId",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationLine_SalesQuotation",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "QuotationId",
                principalSchema: "erp",
                principalTable: "SalesQuotationTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
