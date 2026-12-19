using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// Decyzja 4.1 mapy izolacji (19.12.2026): kartoteka towarów i usług jest prowadzona osobno w każdej spółce.
    /// Kod jest unikalny w spółce, a pozycje oferty i faktury wskazują kartotekę złożonym kluczem (DataAreaId, ItemId).
    /// Pozycja zamówienia nie ma własnej kolumny spółki, więc zgodność spółki kartoteki i zamówienia sprawdza trigger.
    /// Spółka kartoteki i zamówienia jest stała (trigger), więc to sprawdzenie nie zależy od kolejności transakcji.
    /// Istniejące kartoteki dostają spółkę dokumentów, które ich używają. Migracja zatrzymuje się, gdy kartoteka występuje
    /// w dokumentach kilku spółek albo gdy spółki nie da się ustalić (nieużyta kartoteka przy wielu spółkach).
    /// </summary>
    public partial class InventTableCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_InventTable",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationLine_InventTable",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropIndex(
                name: "UQ_ItemId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "InventTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: true);

            // Spółka istniejących kartotek: z dokumentów, które ich używają; bez zgadywania przy wielu spółkach.
            migrationBuilder.Sql(@"
CREATE TEMP TABLE ""InventTableCompanyUsage"" ON COMMIT DROP AS
SELECT DISTINCT ""ItemId"" AS item, ""DataAreaId"" AS company FROM erp.""SalesQuotationLine""
UNION SELECT ""ItemId"", ""DataAreaId"" FROM erp.""SalesInvoiceLine"" WHERE ""ItemId"" IS NOT NULL
UNION SELECT l.""ItemId"", o.""DataAreaId"" FROM erp.""SalesOrderLine"" l JOIN erp.""SalesOrder"" o ON o.""RecId"" = l.""SalesOrderId""
UNION SELECT l.""ItemId"", v.""DataAreaId"" FROM erp.""SalesQuotationVersionLine"" l JOIN erp.""SalesQuotationVersion"" v ON v.""RecId"" = l.""VersionRecId"";

DO $$
DECLARE shared_items integer; companies integer; unassigned integer;
BEGIN
    SELECT count(*) INTO shared_items FROM (SELECT item FROM ""InventTableCompanyUsage"" GROUP BY item HAVING count(*) > 1) s;
    IF shared_items > 0 THEN
        RAISE EXCEPTION 'Kartoteki uzyte w dokumentach wielu spolek: %. Rozdziel je na kartoteki spolek przed migracja InventTableCompany.', shared_items;
    END IF;

    UPDATE erp.""InventTable"" i SET ""DataAreaId"" = u.company FROM ""InventTableCompanyUsage"" u WHERE u.item = i.""RecId"";

    SELECT count(*) INTO companies FROM erp.""Company"";
    IF companies = 1 THEN
        UPDATE erp.""InventTable"" SET ""DataAreaId"" = (SELECT ""DataAreaId"" FROM erp.""Company"") WHERE ""DataAreaId"" IS NULL;
    END IF;

    SELECT count(*) INTO unassigned FROM erp.""InventTable"" WHERE ""DataAreaId"" IS NULL;
    IF unassigned > 0 THEN
        RAISE EXCEPTION 'Kartoteki bez dokumentow, ktorych spolki nie da sie ustalic (wiele spolek): %. Usun je albo uzyj w dokumencie spolki przed migracja InventTableCompany.', unassigned;
    END IF;
END $$;

ALTER TABLE erp.""InventTable"" ALTER COLUMN ""DataAreaId"" SET NOT NULL;");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_InventTable_DataAreaId_RecId",
                schema: "erp",
                table: "InventTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_DataAreaId_ItemId",
                schema: "erp",
                table: "SalesQuotationLine",
                columns: new[] { "DataAreaId", "ItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_ItemId",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "ItemId" });

            migrationBuilder.CreateIndex(
                name: "UQ_InventTable_Company_ItemId",
                schema: "erp",
                table: "InventTable",
                columns: new[] { "DataAreaId", "ItemId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InventTable_Company",
                schema: "erp",
                table: "InventTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_InventTable",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "ItemId" },
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationLine_InventTable",
                schema: "erp",
                table: "SalesQuotationLine",
                columns: new[] { "DataAreaId", "ItemId" },
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumns: new[] { "DataAreaId", "RecId" });

            // Pozycja zamówienia: kartoteka tej samej spółki co zamówienie. Obie spółki są stałe, więc sprawdzenie przy zapisie
            // pozycji wystarcza w każdej kolejności transakcji; istnienie kartoteki pilnuje FK_SalesOrderLine_InventTable.
            migrationBuilder.Sql(@"
CREATE FUNCTION erp.""SalesOrderLine_ItemCompany""() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE order_company text; item_company text;
BEGIN
    SELECT ""DataAreaId"" INTO order_company FROM erp.""SalesOrder"" WHERE ""RecId"" = NEW.""SalesOrderId"";
    SELECT ""DataAreaId"" INTO item_company FROM erp.""InventTable"" WHERE ""RecId"" = NEW.""ItemId"";
    IF order_company IS NOT NULL AND item_company IS NOT NULL AND order_company <> item_company THEN
        RAISE EXCEPTION 'Pozycja zamowienia spolki % wskazuje kartoteke spolki %.', order_company, item_company
            USING ERRCODE = 'foreign_key_violation', CONSTRAINT = 'FK_SalesOrderLine_InventTable_Company',
                  SCHEMA = 'erp', TABLE = 'SalesOrderLine', COLUMN = 'ItemId';
    END IF;
    RETURN NEW;
END $$;

CREATE TRIGGER ""TR_SalesOrderLine_ItemCompany""
    BEFORE INSERT OR UPDATE OF ""ItemId"", ""SalesOrderId"" ON erp.""SalesOrderLine""
    FOR EACH ROW EXECUTE FUNCTION erp.""SalesOrderLine_ItemCompany""();

CREATE FUNCTION erp.""DataAreaId_Immutable""() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'Spolki rekordu %.% nie mozna zmienic.', TG_TABLE_NAME, OLD.""RecId""
        USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_' || TG_TABLE_NAME || '_DataAreaIdImmutable',
              SCHEMA = 'erp', TABLE = TG_TABLE_NAME, COLUMN = 'DataAreaId';
END $$;

CREATE TRIGGER ""TR_InventTable_DataAreaIdImmutable""
    BEFORE UPDATE OF ""DataAreaId"" ON erp.""InventTable""
    FOR EACH ROW WHEN (OLD.""DataAreaId"" IS DISTINCT FROM NEW.""DataAreaId"")
    EXECUTE FUNCTION erp.""DataAreaId_Immutable""();

CREATE TRIGGER ""TR_SalesOrder_DataAreaIdImmutable""
    BEFORE UPDATE OF ""DataAreaId"" ON erp.""SalesOrder""
    FOR EACH ROW WHEN (OLD.""DataAreaId"" IS DISTINCT FROM NEW.""DataAreaId"")
    EXECUTE FUNCTION erp.""DataAreaId_Immutable""();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TRIGGER IF EXISTS ""TR_SalesOrder_DataAreaIdImmutable"" ON erp.""SalesOrder"";
DROP TRIGGER IF EXISTS ""TR_InventTable_DataAreaIdImmutable"" ON erp.""InventTable"";
DROP FUNCTION IF EXISTS erp.""DataAreaId_Immutable""();
DROP TRIGGER IF EXISTS ""TR_SalesOrderLine_ItemCompany"" ON erp.""SalesOrderLine"";
DROP FUNCTION IF EXISTS erp.""SalesOrderLine_ItemCompany""();

DO $$
DECLARE duplicated integer;
BEGIN
    SELECT count(*) INTO duplicated FROM (SELECT ""ItemId"" FROM erp.""InventTable"" GROUP BY ""ItemId"" HAVING count(*) > 1) d;
    IF duplicated > 0 THEN
        RAISE EXCEPTION 'Kody kartotek powtarzaja sie w spolkach: %. Globalny indeks UQ_ItemId nie moze wrocic.', duplicated;
    END IF;
END $$;");

            migrationBuilder.DropForeignKey(
                name: "FK_InventTable_Company",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_InventTable",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationLine_InventTable",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationLine_DataAreaId_ItemId",
                schema: "erp",
                table: "SalesQuotationLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_ItemId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_InventTable_DataAreaId_RecId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropIndex(
                name: "UQ_InventTable_Company_ItemId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "InventTable");

            migrationBuilder.CreateIndex(
                name: "UQ_ItemId",
                schema: "erp",
                table: "InventTable",
                column: "ItemId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_InventTable",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationLine_InventTable",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId");
        }
    }
}
