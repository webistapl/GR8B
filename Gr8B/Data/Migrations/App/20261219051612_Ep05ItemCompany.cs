using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App;

public partial class Ep05ItemCompany : Migration
{
    private static readonly (string Table, string Parent, string ParentKey)[] Lines =
    [
        ("PurchOrderLine", "PurchOrder", "PurchOrderId"),
        ("ProductionTemplateComponent", "ProductionTemplate", "TemplateRecId"),
        ("ProductionOrderComponent", "ProductionOrder", "ProductionOrderRecId")
    ];

    private static readonly string[] ProductionHeaders = ["ProductionTemplate", "ProductionOrder"];
    private static readonly string[] Owners = ["PurchOrder", .. ProductionHeaders];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in ProductionHeaders)
            migrationBuilder.Sql($"""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM erp."{table}" p JOIN erp."InventTable" i ON i."RecId" = p."ItemId"
                               WHERE p."DataAreaId" <> i."DataAreaId") THEN
                        RAISE EXCEPTION 'Niezgodna spółka kartoteki w {table}.';
                    END IF;
                END $$;

                CREATE FUNCTION erp."{table}_ItemCompany"() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM erp."InventTable" i
                                   WHERE i."RecId" = NEW."ItemId" AND i."DataAreaId" = NEW."DataAreaId") THEN
                        RAISE EXCEPTION 'Kartoteka musi należeć do spółki dokumentu.'
                            USING ERRCODE = 'foreign_key_violation', CONSTRAINT = 'FK_{table}_ItemCompany';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER "TR_{table}_ItemCompany" BEFORE INSERT OR UPDATE OF "ItemId" ON erp."{table}"
                    FOR EACH ROW EXECUTE FUNCTION erp."{table}_ItemCompany"();
                """);

        // Nagłówki oraz kartoteki nie zmieniają spółki. Pozycje bez własnej kolumny spółki
        // dziedziczą ją z nagłówka, a zwykłe FK pilnują istnienia obu rekordów.
        foreach (var owner in Owners)
            migrationBuilder.Sql($"""
                CREATE TRIGGER "TR_{owner}_DataAreaIdImmutable"
                    BEFORE UPDATE OF "DataAreaId" ON erp."{owner}"
                    FOR EACH ROW WHEN (OLD."DataAreaId" IS DISTINCT FROM NEW."DataAreaId")
                    EXECUTE FUNCTION erp."DataAreaId_Immutable"();
                """);

        foreach (var (table, parent, parentKey) in Lines)
            migrationBuilder.Sql($"""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM erp."{table}" l
                        JOIN erp."{parent}" p ON p."RecId" = l."{parentKey}"
                        JOIN erp."InventTable" i ON i."RecId" = l."ItemId"
                        WHERE p."DataAreaId" <> i."DataAreaId"
                    ) THEN
                        RAISE EXCEPTION 'Niezgodna spółka kartoteki w {table}.';
                    END IF;
                END $$;

                CREATE FUNCTION erp."{table}_ItemCompany"() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NOT EXISTS (
                            SELECT 1 FROM erp."{parent}" p
                            JOIN erp."InventTable" i ON i."RecId" = NEW."ItemId" AND i."DataAreaId" = p."DataAreaId"
                            WHERE p."RecId" = NEW."{parentKey}"
                        ) THEN
                        RAISE EXCEPTION 'Kartoteka pozycji musi należeć do spółki dokumentu.'
                            USING ERRCODE = 'foreign_key_violation', CONSTRAINT = 'FK_{table}_ItemCompany';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER "TR_{table}_ItemCompany" BEFORE INSERT OR UPDATE OF "ItemId", "{parentKey}" ON erp."{table}"
                    FOR EACH ROW EXECUTE FUNCTION erp."{table}_ItemCompany"();
                """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var (table, _, _) in Lines)
            migrationBuilder.Sql($"""
                DROP TRIGGER "TR_{table}_ItemCompany" ON erp."{table}";
                DROP FUNCTION erp."{table}_ItemCompany"();
                """);
        foreach (var owner in Owners)
            migrationBuilder.Sql($"""DROP TRIGGER "TR_{owner}_DataAreaIdImmutable" ON erp."{owner}";""");

        foreach (var table in ProductionHeaders)
            migrationBuilder.Sql($"""
                DROP TRIGGER "TR_{table}_ItemCompany" ON erp."{table}";
                DROP FUNCTION erp."{table}_ItemCompany"();
                """);
    }
}
