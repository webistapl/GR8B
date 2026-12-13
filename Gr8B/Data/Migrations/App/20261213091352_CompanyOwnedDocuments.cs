using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class CompanyOwnedDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // xmin (token wersji) jest kolumną systemową PostgreSQL i nie jest tworzona migracją.
            // DataAreaId jest wymagane: migrację stosuje się na pustych tabelach (baza od zera, bez danych biznesowych);
            // niepuste tabele muszą najpierw dostać jawny kod spółki, inaczej klucz obcy do erp.Company odrzuci zmianę.
            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_CustTable",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_ProjTable",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_CustId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_ProjectId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesQuotationTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "ProjTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CustTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProjTable_DataAreaId_RecId",
                schema: "erp",
                table: "ProjTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CustTable_DataAreaId_RecId",
                schema: "erp",
                table: "CustTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Company_DataAreaId",
                schema: "erp",
                table: "Company",
                column: "DataAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DataAreaId_CustId",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "CustId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "ProjectId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CustTable_Company",
                schema: "erp",
                table: "CustTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjTable_Company",
                schema: "erp",
                table: "ProjTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_Company",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_CustTable",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_ProjTable",
                schema: "erp",
                table: "SalesQuotationTable",
                columns: new[] { "DataAreaId", "ProjectId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustTable_Company",
                schema: "erp",
                table: "CustTable");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjTable_Company",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_Company",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_CustTable",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesQuotationTable_ProjTable",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_DataAreaId_CustId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesQuotationTable_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProjTable_DataAreaId_RecId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CustTable_DataAreaId_RecId",
                schema: "erp",
                table: "CustTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Company_DataAreaId",
                schema: "erp",
                table: "Company");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesQuotationTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "CustTable");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CustId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_ProjectId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_CustTable",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesQuotationTable_ProjTable",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "ProjectId",
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumn: "RecId");
        }
    }
}
