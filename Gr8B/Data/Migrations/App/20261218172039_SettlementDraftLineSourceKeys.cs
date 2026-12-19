using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class SettlementDraftLineSourceKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_Draft",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_FulfillmentLine",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_OrderLine",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropIndex(
                name: "IX_SettlementDraftLine_SalesOrderLineRecId",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.AddColumn<long>(
                name: "SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Istniejące pozycje dziedziczą zamówienie nagłówka. Pozycja niespójna ze swoim źródłem nie przejdzie nowych FK
            // i zatrzyma migrację zamiast zostać ukryta.
            migrationBuilder.Sql(@"UPDATE erp.""SettlementDraftLine"" l SET ""SalesOrderRecId"" = d.""SalesOrderRecId""
FROM erp.""SettlementDraft"" d WHERE d.""RecId"" = l.""DraftRecId"";
ALTER TABLE erp.""SettlementDraftLine"" ALTER COLUMN ""SalesOrderRecId"" DROP DEFAULT;");
            // 0 służył tylko do dodania kolumny NOT NULL; zastępcza wartość klucza nie zostaje w schemacie (audyt US-006).

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SettlementDraft_RecId_Order",
                schema: "erp",
                table: "SettlementDraft",
                columns: new[] { "RecId", "SalesOrderRecId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesOrderLine_RecId_SalesOrderId",
                schema: "erp",
                table: "SalesOrderLine",
                columns: new[] { "RecId", "SalesOrderId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesFulfillmentLine_RecId_SalesOrderLineRecId",
                schema: "erp",
                table: "SalesFulfillmentLine",
                columns: new[] { "RecId", "SalesOrderLineRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_DraftRecId_SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "DraftRecId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_FulfillmentLineRecId_SalesOrderLineRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "FulfillmentLineRecId", "SalesOrderLineRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_SalesOrderLineRecId_SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "SalesOrderLineRecId", "SalesOrderRecId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_Draft",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "DraftRecId", "SalesOrderRecId" },
                principalSchema: "erp",
                principalTable: "SettlementDraft",
                principalColumns: new[] { "RecId", "SalesOrderRecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_FulfillmentLine",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "FulfillmentLineRecId", "SalesOrderLineRecId" },
                principalSchema: "erp",
                principalTable: "SalesFulfillmentLine",
                principalColumns: new[] { "RecId", "SalesOrderLineRecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_OrderLine",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "SalesOrderLineRecId", "SalesOrderRecId" },
                principalSchema: "erp",
                principalTable: "SalesOrderLine",
                principalColumns: new[] { "RecId", "SalesOrderId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_Draft",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_FulfillmentLine",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SettlementDraftLine_OrderLine",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropIndex(
                name: "IX_SettlementDraftLine_DraftRecId_SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropIndex(
                name: "IX_SettlementDraftLine_FulfillmentLineRecId_SalesOrderLineRecId",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropIndex(
                name: "IX_SettlementDraftLine_SalesOrderLineRecId_SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SettlementDraft_RecId_Order",
                schema: "erp",
                table: "SettlementDraft");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesOrderLine_RecId_SalesOrderId",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesFulfillmentLine_RecId_SalesOrderLineRecId",
                schema: "erp",
                table: "SalesFulfillmentLine");

            migrationBuilder.DropColumn(
                name: "SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraftLine");

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_SalesOrderLineRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "SalesOrderLineRecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_Draft",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "DraftRecId",
                principalSchema: "erp",
                principalTable: "SettlementDraft",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_FulfillmentLine",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "FulfillmentLineRecId",
                principalSchema: "erp",
                principalTable: "SalesFulfillmentLine",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SettlementDraftLine_OrderLine",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "SalesOrderLineRecId",
                principalSchema: "erp",
                principalTable: "SalesOrderLine",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
