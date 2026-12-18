using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-015 (ponowne review P1): pozycja zakupu nie ma FK do kartoteki (ItemId int, model historyczny), więc jej zapis nie
    /// brał blokady FOR KEY SHARE na wierszu kartoteki i mógł minąć się ze zmianą rodzaju (TR_InventTable_KindOfUsedItem).
    /// Trigger przy wstawieniu lub zmianie ItemId robi to, co robi sprawdzenie FK: blokuje wiersz kartoteki FOR KEY SHARE do
    /// końca transakcji (czeka na trwającą zmianę rodzaju; zmiana rodzaju czeka na niezatwierdzoną pozycję) i odrzuca
    /// nieistniejącą kartotekę. Aplikacja nie ma dziś ścieżki zapisu pozycji zakupu; ograniczenie chroni bezpośredni SQL
    /// i przyszłe ścieżki (#171) bez zmiany modelu EF.
    /// </summary>
    public partial class PurchOrderLineItemKeyShare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DO $$
DECLARE orphans integer;
BEGIN
    SELECT count(*) INTO orphans FROM erp.""PurchOrderLine"" l
    WHERE NOT EXISTS (SELECT 1 FROM erp.""InventTable"" i WHERE i.""RecId"" = l.""ItemId"");
    IF orphans > 0 THEN
        RAISE EXCEPTION 'Pozycje zakupu z nieistniejaca kartoteka: %. Popraw je przed migracja PurchOrderLineItemKeyShare.', orphans;
    END IF;
END $$;

CREATE FUNCTION erp.""PurchOrderLine_ItemKeyShare""() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    PERFORM 1 FROM erp.""InventTable"" WHERE ""RecId"" = NEW.""ItemId"" FOR KEY SHARE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Kartoteka % nie istnieje.', NEW.""ItemId""
            USING ERRCODE = 'foreign_key_violation', CONSTRAINT = 'FK_PurchOrderLine_InventTable',
                  SCHEMA = 'erp', TABLE = 'PurchOrderLine', COLUMN = 'ItemId';
    END IF;
    RETURN NEW;
END $$;

CREATE TRIGGER ""TR_PurchOrderLine_ItemKeyShare""
    BEFORE INSERT OR UPDATE OF ""ItemId"" ON erp.""PurchOrderLine""
    FOR EACH ROW EXECUTE FUNCTION erp.""PurchOrderLine_ItemKeyShare""();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TRIGGER IF EXISTS ""TR_PurchOrderLine_ItemKeyShare"" ON erp.""PurchOrderLine"";
DROP FUNCTION IF EXISTS erp.""PurchOrderLine_ItemKeyShare""();");
        }
    }
}
