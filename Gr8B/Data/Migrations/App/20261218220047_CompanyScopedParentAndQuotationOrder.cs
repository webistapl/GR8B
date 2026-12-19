using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <summary>
    /// US-006 / TSK-011: projekt nadrzędny i zamówienie oferty tylko z tej samej spółki (złożone FK) oraz brak zastępczego
    /// DEFAULT 0 w kolumnach FK szansy sprzedaży. Token wersji projektu to systemowa kolumna xmin (bez operacji w schemacie).
    /// Na istniejącej bazie migracja zatrzymuje się z liczbą niezgodnych wierszy i niczego nie poprawia sama.
    /// </summary>
    public partial class CompanyScopedParentAndQuotationOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DO $$
                DECLARE parents integer; orders integer;
                BEGIN
                    SELECT count(*) INTO parents FROM erp.""ProjTable"" c JOIN erp.""ProjTable"" p ON p.""RecId"" = c.""ParentProjId""
                    WHERE p.""DataAreaId"" <> c.""DataAreaId"";
                    SELECT count(*) INTO orders FROM erp.""SalesQuotationTable"" q JOIN erp.""SalesOrder"" o ON o.""RecId"" = q.""SalesOrderId""
                    WHERE o.""DataAreaId"" <> q.""DataAreaId"";
                    IF parents > 0 OR orders > 0 THEN
                        RAISE EXCEPTION 'Projekty z projektem nadrzednym innej spolki: %; oferty z zamowieniem innej spolki: %. Popraw te dane przed migracja CompanyScopedParentAndQuotationOrder.', parents, orders;
                    END IF;
                END $$;");

            // Kolumny wymagane dodane do istniejącej tabeli zachowały DEFAULT 0 (wartość zastępcza EF), nieobecny w modelu.
            migrationBuilder.Sql(@"
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""CustId"" DROP DEFAULT;
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""ResponsibleId"" DROP DEFAULT;
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""StageId"" DROP DEFAULT;");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjTable_ParentProj",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_SalesOrder",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_SalesOrderId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_ProjTable_ParentProjId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DataAreaId_SalesOrderId",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "SalesOrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_DataAreaId_ParentProjId",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "ParentProjId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProjTable_ParentProj",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "ParentProjId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_SalesOrder",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "SalesOrderId" },
                principalSchema: "erp",
                principalTable: "SalesOrder",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""CustId"" SET DEFAULT 0;
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""ResponsibleId"" SET DEFAULT 0;
                ALTER TABLE erp.""CrmOpportunityTable"" ALTER COLUMN ""StageId"" SET DEFAULT 0;");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjTable_ParentProj",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_SalesOrder",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_DataAreaId_SalesOrderId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_ProjTable_DataAreaId_ParentProjId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_SalesOrderId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ParentProjId",
                schema: "erp",
                table: "ProjTable",
                column: "ParentProjId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjTable_ParentProj",
                schema: "erp",
                table: "ProjTable",
                column: "ParentProjId",
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_SalesOrder",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "SalesOrderId",
                principalSchema: "erp",
                principalTable: "SalesOrder",
                principalColumn: "RecId");
        }
    }
}
