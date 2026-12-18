using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OpportunityQuotations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.AddColumn<long>(
                name: "OpportunityId",
                schema: "erp",
                table: "SalesQuotationTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "WonSalesOrderRecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DataAreaId_OpportunityId",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "OpportunityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_WonSalesOrderRecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "WonSalesOrderRecId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "(\"Outcome\" = 'Open' AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) OR (\"Outcome\" = 'Won' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND \"WonSalesOrderRecId\" IS NOT NULL) OR (\"Outcome\" IN ('Lost', 'Cancelled') AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_WonOrder",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "\"WonSalesOrderRecId\" IS NULL OR \"Outcome\" = 'Won'");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_WonSalesOrder",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "WonSalesOrderRecId" },
                principalSchema: "erp",
                principalTable: "SalesOrder",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_Opportunity",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "OpportunityId" },
                principalSchema: "erp",
                principalTable: "CrmOpportunityTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_WonSalesOrder",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_Opportunity",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_DataAreaId_OpportunityId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_WonSalesOrderRecId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_WonOrder",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "OpportunityId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropColumn(
                name: "WonSalesOrderRecId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "(\"Outcome\" = 'Open' AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) OR (\"Outcome\" = 'Won' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL) OR (\"Outcome\" IN ('Lost', 'Cancelled') AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");
        }
    }
}
