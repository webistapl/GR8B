using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// US-012: stan oferty UTR (Utracona), akcja dziennika MarkLost i odnośnik kopii do oferty źródłowej. Stan wstawiany
    /// tylko wtedy, gdy słownik nie ma kodu UTR; Down usuwa wyłącznie wiersz tej migracji i odmawia, gdy jest używany.
    /// </summary>
    public partial class QuotationLostAndCopy : Migration
    {
        private const string Marker = "Seed: oferta utracona";
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange");

            migrationBuilder.AddColumn<long>(
                name: "CopiedFromQuotationRecId",
                schema: "erp",
                table: "SalesQuotationTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CopiedFrom",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "CopiedFromQuotationRecId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                sql: "\"Action\" IN ('Release','NewRevision','Handover','Convert','MarkLost')");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_CopiedFrom",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "CopiedFromQuotationRecId" },
                principalSchema: "erp",
                principalTable: "SalesQuotationTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql($@"
                INSERT INTO erp.""SalesQuotationStatus"" (""StatusId"", ""StatusCode"", ""StatusName"", ""Description"", ""IsActive"", ""IsDefault"")
                SELECT (SELECT COALESCE(MAX(""StatusId""), 0) + 1 FROM erp.""SalesQuotationStatus""), 'UTR', 'Utracona', '{Marker}', TRUE, FALSE
                WHERE NOT EXISTS (SELECT 1 FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'UTR');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM erp.""SalesQuotationTable"" q JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" = q.""SalesQuotationStatus""
                               WHERE s.""StatusCode"" = 'UTR' AND s.""Description"" = '{Marker}')
                       OR EXISTS (SELECT 1 FROM erp.""SalesQuotationStatusChange"" c JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" IN (c.""FromStatus"", c.""ToStatus"")
                               WHERE s.""StatusCode"" = 'UTR' AND s.""Description"" = '{Marker}') THEN
                        RAISE EXCEPTION 'Stan UTR jest używany przez oferty lub dziennik; wycofanie migracji wymaga ręcznej decyzji.';
                    END IF;
                    DELETE FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'UTR' AND ""Description"" = '{Marker}';
                END $$;");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_CopiedFrom",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_CopiedFrom",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange");

            migrationBuilder.DropColumn(
                name: "CopiedFromQuotationRecId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                sql: "\"Action\" IN ('Release','NewRevision','Handover','Convert')");
        }
    }
}
