using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// TSK-017 (review P1): oferta wskazuje szansę razem z klientem. Rozbieżność klienta oferty i szansy jest odrzucana przez bazę
    /// także z pominięciem aplikacji, a klienta szansy z ofertami nie da się zmienić (ON UPDATE NO ACTION). Migracja zatrzymuje się
    /// na istniejących ofertach z szansą innego klienta zamiast je poprawiać.
    /// </summary>
    public partial class QuotationOpportunityCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UQ_CrmOpportunity_Company_RecId_Cust",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "RecId", "CustId" },
                unique: true);

            migrationBuilder.Sql(@"
DO $$
DECLARE mismatched integer;
BEGIN
    SELECT count(*) INTO mismatched FROM erp.""SalesQuotationTable"" q
    JOIN erp.""CrmOpportunityTable"" o ON o.""RecId"" = q.""OpportunityId"" AND o.""DataAreaId"" = q.""DataAreaId""
    WHERE o.""CustId"" <> q.""CustId"";
    IF mismatched > 0 THEN
        RAISE EXCEPTION 'Oferty z szansa innego klienta: %. Popraw je przed migracja QuotationOpportunityCustomer.', mismatched;
    END IF;
END $$;

ALTER TABLE erp.""SalesQuotationTable"" ADD CONSTRAINT ""FK_SalesQuotationTable_OpportunityCustomer""
    FOREIGN KEY (""DataAreaId"", ""OpportunityId"", ""CustId"")
    REFERENCES erp.""CrmOpportunityTable"" (""DataAreaId"", ""RecId"", ""CustId"") ON DELETE RESTRICT;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE erp.""SalesQuotationTable"" DROP CONSTRAINT IF EXISTS ""FK_SalesQuotationTable_OpportunityCustomer"";");

            migrationBuilder.DropIndex(
                name: "UQ_CrmOpportunity_Company_RecId_Cust",
                schema: "erp",
                table: "CrmOpportunityTable");
        }
    }
}
