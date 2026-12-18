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

            migrationBuilder.AlterColumn<long>(
                name: "ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderLine_ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                column: "ItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrderLine_InventTable",
                schema: "erp",
                table: "PurchOrderLine",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Powrót do integer wymaga, by każdy ItemId mieścił się w zakresie int; inaczej Down zatrzyma się na konwersji.
            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrderLine_InventTable",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrderLine_ItemId",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");
        }
    }
}
