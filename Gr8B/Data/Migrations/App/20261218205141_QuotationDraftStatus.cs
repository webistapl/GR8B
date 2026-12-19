using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// Stan oferty ROB (Robocza): jedyny edytowalny stan i status nadawany nowej ofercie (US-007/TSK-019, TSK-020).
    /// Wstawiany tylko wtedy, gdy słownik nie ma kodu ROB; istniejący wiersz zostaje bez zmian. Domyślny jest tylko wtedy,
    /// gdy słownik nie ma innego aktywnego stanu domyślnego — wybór między dwoma domyślnymi należy do administratora,
    /// a tworzenie oferty do tego czasu kończy się kontrolowanym komunikatem.
    /// </summary>
    public partial class QuotationDraftStatus : Migration
    {
        private const string Marker = "Seed: roboczy stan oferty";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
                INSERT INTO erp.""SalesQuotationStatus"" (""StatusId"", ""StatusCode"", ""StatusName"", ""Description"", ""IsActive"", ""IsDefault"")
                SELECT (SELECT COALESCE(MAX(""StatusId""), 0) + 1 FROM erp.""SalesQuotationStatus""), 'ROB', 'Robocza', '{Marker}', TRUE,
                       NOT EXISTS (SELECT 1 FROM erp.""SalesQuotationStatus"" WHERE ""IsDefault"" AND ""IsActive"")
                WHERE NOT EXISTS (SELECT 1 FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'ROB');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Usuwa wyłącznie wiersz wstawiony przez tę migrację i tylko wtedy, gdy nic go nie używa.
            migrationBuilder.Sql($@"
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM erp.""SalesQuotationTable"" q JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" = q.""SalesQuotationStatus""
                               WHERE s.""StatusCode"" = 'ROB' AND s.""Description"" = '{Marker}')
                       OR EXISTS (SELECT 1 FROM erp.""SalesQuotationStatusChange"" c JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" IN (c.""FromStatus"", c.""ToStatus"")
                               WHERE s.""StatusCode"" = 'ROB' AND s.""Description"" = '{Marker}') THEN
                        RAISE EXCEPTION 'Stan ROB jest używany przez oferty lub dziennik; wycofanie migracji wymaga ręcznej decyzji.';
                    END IF;
                    DELETE FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'ROB' AND ""Description"" = '{Marker}';
                END $$;");
        }
    }
}
