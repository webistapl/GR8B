using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-020: stan oferty WYD (Wydana), wymagany przez wydanie wersji. Wstawiany tylko wtedy, gdy słownik nie ma jeszcze
    /// kodu WYD; istniejący wiersz (także nieaktywny) zostaje bez zmian, bo to decyzja administratora słownika.
    /// StatusId to kolejny wolny numer; logika używa wyłącznie kodu, nie RecId ani StatusId.
    /// </summary>
    public partial class QuotationReleasedStatus : Migration
    {
        private const string Marker = "TSK-020: stan wydanej wersji oferty";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
                INSERT INTO erp.""SalesQuotationStatus"" (""StatusId"", ""StatusCode"", ""StatusName"", ""Description"", ""IsActive"", ""IsDefault"")
                SELECT (SELECT COALESCE(MAX(""StatusId""), 0) + 1 FROM erp.""SalesQuotationStatus""), 'WYD', 'Wydana', '{Marker}', TRUE, FALSE
                WHERE NOT EXISTS (SELECT 1 FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'WYD');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Usuwa wyłącznie wiersz wstawiony przez tę migrację i tylko wtedy, gdy nic go nie używa.
            migrationBuilder.Sql($@"
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM erp.""SalesQuotationTable"" q JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" = q.""SalesQuotationStatus""
                               WHERE s.""StatusCode"" = 'WYD' AND s.""Description"" = '{Marker}')
                       OR EXISTS (SELECT 1 FROM erp.""SalesQuotationStatusChange"" c JOIN erp.""SalesQuotationStatus"" s ON s.""RecId"" IN (c.""FromStatus"", c.""ToStatus"")
                               WHERE s.""StatusCode"" = 'WYD' AND s.""Description"" = '{Marker}') THEN
                        RAISE EXCEPTION 'Stan WYD jest używany przez oferty lub dziennik; wycofanie migracji wymaga ręcznej decyzji.';
                    END IF;
                    DELETE FROM erp.""SalesQuotationStatus"" WHERE ""StatusCode"" = 'WYD' AND ""Description"" = '{Marker}';
                END $$;");
        }
    }
}
