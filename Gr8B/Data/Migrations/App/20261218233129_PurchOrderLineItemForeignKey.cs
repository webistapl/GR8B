using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-015 (review P1): pozycja zakupu wskazuje kartotekę rzeczywistym FK (ItemId int → bigint, jak RecId kartoteki).
    /// Zapis pozycji blokuje kartotekę FOR KEY SHARE, więc zmiana rodzaju (TR_InventTable_KindOfUsedItem) i usunięcie czekają
    /// na transakcję pozycji; usunięcie użytej kartoteki jest odrzucane, a pozycja nieistniejącej kartoteki nie powstaje.
    /// Istniejące sieroty zatrzymują migrację z liczbą wierszy; migracja niczego sama nie poprawia.
    /// </summary>
    public partial class PurchOrderLineItemForeignKey : Migration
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
                        RAISE EXCEPTION 'Pozycje zakupu z nieistniejaca kartoteka: %. Popraw je przed migracja PurchOrderLineItemForeignKey.', orphans;
                    END IF;
                END $$;");

            // EP-05 tworzy równoważny FK, indeks i bigint we własnej wcześniejszej migracji.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'erp."PurchOrderLine"'::regclass AND conname = 'FK_PurchOrderLine_Item') THEN
                        ALTER TABLE erp."PurchOrderLine" ALTER COLUMN "ItemId" TYPE bigint;
                        CREATE INDEX "IX_PurchOrderLine_ItemId" ON erp."PurchOrderLine" ("ItemId");
                        ALTER TABLE erp."PurchOrderLine" ADD CONSTRAINT "FK_PurchOrderLine_InventTable"
                            FOREIGN KEY ("ItemId") REFERENCES erp."InventTable" ("RecId") ON DELETE RESTRICT;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'erp."PurchOrderLine"'::regclass AND conname = 'FK_PurchOrderLine_InventTable') THEN
                        ALTER TABLE erp."PurchOrderLine" DROP CONSTRAINT "FK_PurchOrderLine_InventTable";
                        DROP INDEX erp."IX_PurchOrderLine_ItemId";
                        ALTER TABLE erp."PurchOrderLine" ALTER COLUMN "ItemId" TYPE integer;
                    END IF;
                END $$;
                """);
        }
    }
}
