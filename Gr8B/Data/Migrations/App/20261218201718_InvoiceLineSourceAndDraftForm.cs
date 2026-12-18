using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class InvoiceLineSourceAndDraftForm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_SalesOrderLine",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceLine_SalesOrderLineId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.AddColumn<long>(
                name: "SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceLine",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesOrderLine_SalesOrderId_RecId",
                schema: "erp",
                table: "SalesOrderLine",
                columns: new[] { "SalesOrderId", "RecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_SalesQuotationId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "SalesQuotationId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_SalesOrderId_SalesOrderLineId",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "SalesOrderId", "SalesOrderLineId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesInvoiceLine_OrderLineHasOrder",
                schema: "erp",
                table: "SalesInvoiceLine",
                sql: "\"SalesOrderLineId\" IS NULL OR \"SalesOrderId\" IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_SalesOrderLine",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "SalesOrderId", "SalesOrderLineId" },
                principalSchema: "erp",
                principalTable: "SalesOrderLine",
                principalColumns: new[] { "SalesOrderId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_SalesQuotation",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "SalesQuotationId" },
                principalSchema: "erp",
                principalTable: "SalesQuotationTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            // Zamówienie pozycji = zamówienie nagłówka faktury tej samej spółki. Nagłówek ma zamówienie opcjonalne,
            // więc klucza (DataAreaId, RecId, SalesOrderId) nie da się opisać jako klucza alternatywnego EF:
            // ograniczenia tworzy SQL (MATCH SIMPLE: pozycja bez zamówienia nie jest sprawdzana, a CK_SalesInvoiceLine_OrderLineHasOrder
            // wymaga zamówienia przy pozycji ze źródłem). Usunięcie nagłówka usuwa pozycje jak FK_SalesInvoiceLine_SalesInvoice.
            migrationBuilder.Sql("""
                ALTER TABLE erp."SalesInvoiceTable"
                    ADD CONSTRAINT "UQ_SalesInvoiceTable_Company_RecId_SalesOrder" UNIQUE ("DataAreaId", "RecId", "SalesOrderId");
                ALTER TABLE erp."SalesInvoiceLine"
                    ADD CONSTRAINT "FK_SalesInvoiceLine_InvoiceOrder" FOREIGN KEY ("DataAreaId", "InvoiceId", "SalesOrderId")
                    REFERENCES erp."SalesInvoiceTable" ("DataAreaId", "RecId", "SalesOrderId") ON DELETE CASCADE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE erp."SalesInvoiceLine" DROP CONSTRAINT "FK_SalesInvoiceLine_InvoiceOrder";
                ALTER TABLE erp."SalesInvoiceTable" DROP CONSTRAINT "UQ_SalesInvoiceTable_Company_RecId_SalesOrder";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_SalesOrderLine",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_SalesQuotation",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesOrderLine_SalesOrderId_RecId",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_SalesQuotationId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceLine_SalesOrderId_SalesOrderLineId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesInvoiceLine_OrderLineHasOrder",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropColumn(
                name: "SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_SalesOrderLineId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "SalesOrderLineId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_SalesOrderLine",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "SalesOrderLineId",
                principalSchema: "erp",
                principalTable: "SalesOrderLine",
                principalColumn: "RecId");
        }
    }
}
