using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// Decyzja po #183: nowa faktura robocza do zamówienia wymaga projektu zamówienia. Projekt faktury jest projektem
    /// zamówienia (InvoiceSourceConsistency), więc wystarczy wymagać projektu na fakturze, gdy wiersz powstaje albo dostaje
    /// nowe zamówienie lub traci projekt. Istniejące faktury do zamówień bez projektu zostają bez zmian (nie walidujemy
    /// ich wstecz i można je edytować bez zmiany zamówienia); użytkownik rozwiązuje je ręcznie przed potwierdzeniem zamówienia.
    /// </summary>
    public partial class InvoiceRequiresOrderProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE FUNCTION erp.""SalesInvoiceTable_OrderRequiresProject""() RETURNS trigger LANGUAGE plpgsql AS $fn$
                BEGIN
                    -- Zamówienie spoza spółki lub nieistniejące zostawiamy kluczom obcym (własny komunikat FK).
                    IF NEW.""SalesOrderId"" IS NOT NULL AND NEW.""ProjectId"" IS NULL AND (TG_OP = 'INSERT'
                        OR OLD.""SalesOrderId"" IS DISTINCT FROM NEW.""SalesOrderId"" OR OLD.""ProjectId"" IS NOT NULL)
                        AND EXISTS (SELECT 1 FROM erp.""SalesOrder"" o
                            WHERE o.""DataAreaId"" = NEW.""DataAreaId"" AND o.""RecId"" = NEW.""SalesOrderId"" AND o.""ProjId"" IS NULL) THEN
                        RAISE EXCEPTION 'Faktura do zamówienia wymaga projektu zamówienia.'
                            USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_SalesInvoiceTable_OrderRequiresProject';
                    END IF;
                    RETURN NEW;
                END $fn$;
                CREATE TRIGGER ""tr_SalesInvoiceTable_OrderRequiresProject""
                    BEFORE INSERT OR UPDATE OF ""SalesOrderId"", ""ProjectId"" ON erp.""SalesInvoiceTable""
                    FOR EACH ROW EXECUTE FUNCTION erp.""SalesInvoiceTable_OrderRequiresProject""();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP TRIGGER ""tr_SalesInvoiceTable_OrderRequiresProject"" ON erp.""SalesInvoiceTable"";
                DROP FUNCTION erp.""SalesInvoiceTable_OrderRequiresProject""();");
        }
    }
}
