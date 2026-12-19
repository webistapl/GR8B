using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ItemCardKinds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "VendorId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "InventTypeId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 1L);

            migrationBuilder.AlterColumn<long>(
                name: "CurrencyId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 11L);

            migrationBuilder.AddColumn<string>(
                name: "FulfillmentMethod",
                schema: "erp",
                table: "InventTable",
                type: "character varying(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ItemKind",
                schema: "erp",
                table: "InventTable",
                type: "character varying(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            // xmin (token wersji kartoteki) to kolumna systemowa PostgreSQL i nie jest tworzona migracją.

            // Dane deweloperskie sprzed TSK-015 (start z pustej bazy, bez ETL): istniejące kartoteki dostają jawny rodzaj
            // i sposób realizacji towaru kupowanego; do weryfikacji na karcie. Nowe kartoteki wybierają je w formularzu.
            migrationBuilder.Sql("UPDATE erp.\"InventTable\" SET \"ItemKind\" = 'GOODS', \"FulfillmentMethod\" = 'PURCHASE'");
            // Dostawca stał się opcjonalny: nieistniejący dostawca (np. 0) staje się brakiem dostawcy, a nie błędem FK.
            migrationBuilder.Sql("UPDATE erp.\"InventTable\" i SET \"VendorId\" = NULL WHERE NOT EXISTS (SELECT 1 FROM erp.\"VendTable\" v WHERE v.\"RecId\" = i.\"VendorId\")");
            // Kolumny kodów nie mają wartości domyślnej w modelu.
            migrationBuilder.Sql("ALTER TABLE erp.\"InventTable\" ALTER COLUMN \"ItemKind\" DROP DEFAULT, ALTER COLUMN \"FulfillmentMethod\" DROP DEFAULT");

            migrationBuilder.CreateIndex(
                name: "IX_InventTable_UnitId",
                schema: "erp",
                table: "InventTable",
                column: "UnitId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventTable_FulfillmentMethod",
                schema: "erp",
                table: "InventTable",
                sql: "\"FulfillmentMethod\" IN ('PURCHASE', 'PRODUCTION', 'OWN_WORK')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventTable_ItemId",
                schema: "erp",
                table: "InventTable",
                sql: "length(btrim(\"ItemId\")) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventTable_ItemKind",
                schema: "erp",
                table: "InventTable",
                sql: "\"ItemKind\" IN ('GOODS', 'SERVICE')");

            migrationBuilder.AddForeignKey(
                name: "FK_InventTable_Currency",
                schema: "erp",
                table: "InventTable",
                column: "CurrencyId",
                principalSchema: "erp",
                principalTable: "CurrencyTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventTable_InventGroup",
                schema: "erp",
                table: "InventTable",
                column: "InventGroupId",
                principalSchema: "erp",
                principalTable: "InventGroupTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventTable_Unit",
                schema: "erp",
                table: "InventTable",
                column: "UnitId",
                principalSchema: "erp",
                principalTable: "UnitTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InventTable_Vendor",
                schema: "erp",
                table: "InventTable",
                column: "VendorId",
                principalSchema: "erp",
                principalTable: "VendTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventTable_Currency",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropForeignKey(
                name: "FK_InventTable_InventGroup",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropForeignKey(
                name: "FK_InventTable_Unit",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropForeignKey(
                name: "FK_InventTable_Vendor",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropIndex(
                name: "IX_InventTable_UnitId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventTable_FulfillmentMethod",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventTable_ItemId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventTable_ItemKind",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropColumn(
                name: "FulfillmentMethod",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropColumn(
                name: "ItemKind",
                schema: "erp",
                table: "InventTable");

            // Poprzedni model wymagał dostawcy (bez FK): brak dostawcy wraca jako 0, jak w danych sprzed TSK-015.
            migrationBuilder.Sql("UPDATE erp.\"InventTable\" SET \"VendorId\" = 0 WHERE \"VendorId\" IS NULL");

            migrationBuilder.AlterColumn<long>(
                name: "VendorId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "InventTypeId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: false,
                defaultValue: 1L,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "CurrencyId",
                schema: "erp",
                table: "InventTable",
                type: "bigint",
                nullable: false,
                defaultValue: 11L,
                oldClrType: typeof(long),
                oldType: "bigint");
        }
    }
}
