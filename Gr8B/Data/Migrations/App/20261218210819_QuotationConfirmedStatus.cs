using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-023/024: stan oferty POT (Potwierdzona) po konwersji do zamówienia i akcja dziennika Convert. Stan wstawiany tylko
    /// wtedy, gdy słownik nie ma kodu POT; istniejący wiersz zostaje bez zmian. Down usuwa wyłącznie wiersz tej migracji
    /// i odmawia, gdy używa go oferta lub dziennik.
    /// </summary>
    public partial class QuotationConfirmedStatus : Migration
    {
        private const string Marker = "Seed: oferta przekonwertowana do zamówienia";
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                sql: "\"Action\" IN ('Release','NewRevision','Handover','Convert')");

            migrationBuilder.Sql($@"
                INSERT INTO erp.""SalesQuotationStatus"" (""StatusId"", ""StatusCode"", ""StatusName"", ""Description"", ""IsActive"", ""IsDefault"")
                SELECT (SELECT COALESCE(MAX(""StatusId""), 0) + 1 FROM erp.""SalesQuotationStatus""), 'POT', 'Potwierdzona', '{Marker}', TRUE, FALSE
                WHERE NOT EXISTS (SELECT 1 FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'POT');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM erp.""SalesQuotationTable"" q JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" = q.""SalesQuotationStatus""
                               WHERE s.""StatusCode"" = 'POT' AND s.""Description"" = '{Marker}')
                       OR EXISTS (SELECT 1 FROM erp.""SalesQuotationStatusChange"" c JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" IN (c.""FromStatus"", c.""ToStatus"")
                               WHERE s.""StatusCode"" = 'POT' AND s.""Description"" = '{Marker}') THEN
                        RAISE EXCEPTION 'Stan POT jest używany przez oferty lub dziennik; wycofanie migracji wymaga ręcznej decyzji.';
                    END IF;
                    DELETE FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'POT' AND ""Description"" = '{Marker}';
                END $$;");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesQuotationStatusChange_Action",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                sql: "\"Action\" IN ('Release','NewRevision','Handover')");
        }
    }
}
