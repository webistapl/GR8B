using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-015 (review P1): rodzaj (towar/usługa) kartoteki użytej w dokumentach jest stały we wszystkich ścieżkach zapisu.
    /// Pozycja dokumentu trzyma na wierszu kartoteki blokadę FOR KEY SHARE (sprawdzenie FK) do końca swojej transakcji,
    /// a zwykły UPDATE kartoteki bierze FOR NO KEY UPDATE, który z nią nie koliduje. Trigger przy zmianie rodzaju podnosi
    /// blokadę do FOR UPDATE: czeka na niezatwierdzone pozycje dokumentów, a dokumenty zapisywane później czekają na zmianę.
    /// Dopiero potem sprawdza użycie na świeżym odczycie (READ COMMITTED), więc w żadnej kolejności transakcji nie powstanie
    /// dokument z kartoteką o zmienionym rodzaju. Lista tabel odpowiada ItemCardService.IsUsedAsync; pozycje zakupu nie mają
    /// FK do kartoteki (ItemId int), więc blokadę FOR KEY SHARE bierze dla nich trigger z migracji PurchOrderLineItemKeyShare.
    /// </summary>
    public partial class ItemKindOfUsedItemGuard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE FUNCTION erp.""InventTable_KindOfUsedItem""() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    PERFORM 1 FROM erp.""InventTable"" WHERE ""RecId"" = NEW.""RecId"" FOR UPDATE;
    IF EXISTS (SELECT 1 FROM erp.""SalesQuotationLine"" WHERE ""ItemId"" = NEW.""RecId"")
       OR EXISTS (SELECT 1 FROM erp.""SalesOrderLine"" WHERE ""ItemId"" = NEW.""RecId"")
       OR EXISTS (SELECT 1 FROM erp.""SalesAgreementLine"" WHERE ""ItemId"" = NEW.""RecId"")
       OR EXISTS (SELECT 1 FROM erp.""SalesInvoiceLine"" WHERE ""ItemId"" = NEW.""RecId"")
       OR EXISTS (SELECT 1 FROM erp.""PurchOrderLine"" WHERE ""ItemId"" = NEW.""RecId"") THEN
        RAISE EXCEPTION 'Kartoteka % jest uzyta w dokumentach, wiec nie mozna zmienic jej rodzaju.', OLD.""ItemId""
            USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_InventTable_KindOfUsedItem',
                  SCHEMA = 'erp', TABLE = 'InventTable', COLUMN = 'ItemKind';
    END IF;
    RETURN NEW;
END $$;

CREATE TRIGGER ""TR_InventTable_KindOfUsedItem""
    BEFORE UPDATE OF ""ItemKind"" ON erp.""InventTable""
    FOR EACH ROW WHEN (OLD.""ItemKind"" IS DISTINCT FROM NEW.""ItemKind"")
    EXECUTE FUNCTION erp.""InventTable_KindOfUsedItem""();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TRIGGER IF EXISTS ""TR_InventTable_KindOfUsedItem"" ON erp.""InventTable"";
DROP FUNCTION IF EXISTS erp.""InventTable_KindOfUsedItem""();");
        }
    }
}
