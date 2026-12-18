using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class InvoiceSourceConsistency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Trwała zgodność faktury roboczej z jej źródłami (decyzja review #183, InvoiceSourceIntegrity):
            // klient faktury = klient zamówienia, projekt faktury = projekt zamówienia (także brak projektu),
            // projekt z klientem należy do klienta faktury. Część wyrażalna deklaratywnie to złożone FK do zamówienia;
            // przypadki z opcjonalnym projektem (faktura bez projektu, zamówienie z projektem) i klientem projektu
            // (projekt bez klienta nie ogranicza faktury) egzekwują wyzwalacze, które blokują wiersz źródła (FOR SHARE),
            // więc równoległa zmiana źródła i zapis faktury szeregują się, a druga transakcja widzi wynik pierwszej.

            // Istniejące dane: bez zgadywania - niezgodne faktury zatrzymują migrację z opisem.
            migrationBuilder.Sql(@"DO $$
                DECLARE bad_customer bigint; bad_project bigint; bad_project_customer bigint;
                BEGIN
                    SELECT count(*) INTO bad_customer FROM erp.""SalesInvoiceTable"" i
                        JOIN erp.""SalesOrder"" o ON o.""RecId"" = i.""SalesOrderId"" AND o.""DataAreaId"" = i.""DataAreaId""
                        WHERE o.""CustId"" IS DISTINCT FROM i.""CustId"";
                    SELECT count(*) INTO bad_project FROM erp.""SalesInvoiceTable"" i
                        JOIN erp.""SalesOrder"" o ON o.""RecId"" = i.""SalesOrderId"" AND o.""DataAreaId"" = i.""DataAreaId""
                        WHERE o.""ProjId"" IS DISTINCT FROM i.""ProjectId"";
                    SELECT count(*) INTO bad_project_customer FROM erp.""SalesInvoiceTable"" i
                        JOIN erp.""ProjTable"" p ON p.""RecId"" = i.""ProjectId"" AND p.""DataAreaId"" = i.""DataAreaId""
                        WHERE p.""CustId"" IS NOT NULL AND p.""CustId"" <> i.""CustId"";
                    IF bad_customer > 0 OR bad_project > 0 OR bad_project_customer > 0 THEN
                        RAISE EXCEPTION 'Faktury z klientem innym niz klient zamowienia: %; z projektem innym niz projekt zamowienia: %; z projektem innego klienta: %. Popraw te dane przed migracja InvoiceSourceConsistency.', bad_customer, bad_project, bad_project_customer;
                    END IF;
                END $$;");

            // Klient i projekt zamówienia jako cel złożonych FK faktury (kolumny opcjonalne, więc SQL, nie klucz alternatywny EF).
            // Zmiana klienta lub projektu zamówienia wskazywanego przez fakturę jest odrzucana (NO ACTION).
            migrationBuilder.Sql(@"
                ALTER TABLE erp.""SalesOrder"" ADD CONSTRAINT ""UQ_SalesOrder_Company_RecId_Cust"" UNIQUE (""DataAreaId"", ""RecId"", ""CustId"");
                ALTER TABLE erp.""SalesOrder"" ADD CONSTRAINT ""UQ_SalesOrder_Company_RecId_Project"" UNIQUE (""DataAreaId"", ""RecId"", ""ProjId"");
                ALTER TABLE erp.""SalesInvoiceTable"" ADD CONSTRAINT ""FK_SalesInvoiceTable_OrderCustomer""
                    FOREIGN KEY (""DataAreaId"", ""SalesOrderId"", ""CustId"") REFERENCES erp.""SalesOrder"" (""DataAreaId"", ""RecId"", ""CustId"");
                ALTER TABLE erp.""SalesInvoiceTable"" ADD CONSTRAINT ""FK_SalesInvoiceTable_OrderProject""
                    FOREIGN KEY (""DataAreaId"", ""SalesOrderId"", ""ProjectId"") REFERENCES erp.""SalesOrder"" (""DataAreaId"", ""RecId"", ""ProjId"");");

            migrationBuilder.Sql(@"
                CREATE FUNCTION erp.""SalesInvoiceTable_SourceConsistency""() RETURNS trigger LANGUAGE plpgsql AS $fn$
                DECLARE order_project bigint; project_customer bigint;
                BEGIN
                    IF NEW.""SalesOrderId"" IS NOT NULL THEN
                        SELECT o.""ProjId"" INTO order_project FROM erp.""SalesOrder"" o
                            WHERE o.""RecId"" = NEW.""SalesOrderId"" AND o.""DataAreaId"" = NEW.""DataAreaId"" FOR SHARE;
                        IF FOUND AND order_project IS NOT NULL AND NEW.""ProjectId"" IS NULL THEN
                            RAISE EXCEPTION 'Projekt faktury musi być projektem zamówienia.'
                                USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_SalesInvoiceTable_OrderProject';
                        END IF;
                    END IF;
                    IF NEW.""ProjectId"" IS NOT NULL THEN
                        SELECT p.""CustId"" INTO project_customer FROM erp.""ProjTable"" p
                            WHERE p.""RecId"" = NEW.""ProjectId"" AND p.""DataAreaId"" = NEW.""DataAreaId"" FOR SHARE;
                        IF project_customer IS NOT NULL AND project_customer <> NEW.""CustId"" THEN
                            RAISE EXCEPTION 'Projekt dotyczy innego klienta niż faktura.'
                                USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_SalesInvoiceTable_ProjectCustomer';
                        END IF;
                    END IF;
                    RETURN NEW;
                END $fn$;
                CREATE TRIGGER ""tr_SalesInvoiceTable_SourceConsistency""
                    BEFORE INSERT OR UPDATE OF ""SalesOrderId"", ""ProjectId"", ""CustId"" ON erp.""SalesInvoiceTable""
                    FOR EACH ROW EXECUTE FUNCTION erp.""SalesInvoiceTable_SourceConsistency""();

                CREATE FUNCTION erp.""SalesOrder_InvoiceProject""() RETURNS trigger LANGUAGE plpgsql AS $fn$
                BEGIN
                    IF NEW.""ProjId"" IS NOT NULL AND EXISTS (SELECT 1 FROM erp.""SalesInvoiceTable"" i
                        WHERE i.""DataAreaId"" = NEW.""DataAreaId"" AND i.""SalesOrderId"" = NEW.""RecId"" AND i.""ProjectId"" IS NULL) THEN
                        RAISE EXCEPTION 'Zamówienie ma faktury robocze bez projektu.'
                            USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_SalesInvoiceTable_OrderProject';
                    END IF;
                    RETURN NEW;
                END $fn$;
                CREATE TRIGGER ""tr_SalesOrder_InvoiceProject""
                    AFTER UPDATE OF ""ProjId"" ON erp.""SalesOrder""
                    FOR EACH ROW EXECUTE FUNCTION erp.""SalesOrder_InvoiceProject""();

                CREATE FUNCTION erp.""ProjTable_InvoiceCustomer""() RETURNS trigger LANGUAGE plpgsql AS $fn$
                BEGIN
                    IF NEW.""CustId"" IS NOT NULL AND EXISTS (SELECT 1 FROM erp.""SalesInvoiceTable"" i
                        WHERE i.""DataAreaId"" = NEW.""DataAreaId"" AND i.""ProjectId"" = NEW.""RecId"" AND i.""CustId"" <> NEW.""CustId"") THEN
                        RAISE EXCEPTION 'Projekt ma faktury robocze innego klienta.'
                            USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_SalesInvoiceTable_ProjectCustomer';
                    END IF;
                    RETURN NEW;
                END $fn$;
                CREATE TRIGGER ""tr_ProjTable_InvoiceCustomer""
                    AFTER UPDATE OF ""CustId"" ON erp.""ProjTable""
                    FOR EACH ROW EXECUTE FUNCTION erp.""ProjTable_InvoiceCustomer""();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP TRIGGER ""tr_ProjTable_InvoiceCustomer"" ON erp.""ProjTable"";
                DROP FUNCTION erp.""ProjTable_InvoiceCustomer""();
                DROP TRIGGER ""tr_SalesOrder_InvoiceProject"" ON erp.""SalesOrder"";
                DROP FUNCTION erp.""SalesOrder_InvoiceProject""();
                DROP TRIGGER ""tr_SalesInvoiceTable_SourceConsistency"" ON erp.""SalesInvoiceTable"";
                DROP FUNCTION erp.""SalesInvoiceTable_SourceConsistency""();
                ALTER TABLE erp.""SalesInvoiceTable"" DROP CONSTRAINT ""FK_SalesInvoiceTable_OrderProject"";
                ALTER TABLE erp.""SalesInvoiceTable"" DROP CONSTRAINT ""FK_SalesInvoiceTable_OrderCustomer"";
                ALTER TABLE erp.""SalesOrder"" DROP CONSTRAINT ""UQ_SalesOrder_Company_RecId_Project"";
                ALTER TABLE erp.""SalesOrder"" DROP CONSTRAINT ""UQ_SalesOrder_Company_RecId_Cust"";");
        }
    }
}
