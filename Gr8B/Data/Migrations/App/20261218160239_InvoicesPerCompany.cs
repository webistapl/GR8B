using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class InvoicesPerCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_Project",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_SalesInvoice",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_CustTable",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_ProjTable",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_SalesOrder",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceTable_SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "UQ_SalesInvoiceTable_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesInvoiceTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesInvoiceLine",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesInvoiceTable_DataAreaId_RecId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_CustId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "CustId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "SalesOrderId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceTable_Company_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "InvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "InvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "ProjectId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_Company",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_Project",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "ProjectId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_SalesInvoice",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "DataAreaId", "InvoiceId" },
                principalSchema: "erp",
                principalTable: "SalesInvoiceTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_Company",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_CustTable",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_ProjTable",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "ProjectId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_SalesOrder",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "DataAreaId", "SalesOrderId" },
                principalSchema: "erp",
                principalTable: "SalesOrder",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_Company",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_Project",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceLine_SalesInvoice",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_Company",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_CustTable",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_ProjTable",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoiceTable_SalesOrder",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesInvoiceTable_DataAreaId_RecId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_CustId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceTable_DataAreaId_SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "UQ_SalesInvoiceTable_Company_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoiceLine_DataAreaId_ProjectId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesInvoiceTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "SalesInvoiceLine");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceTable_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "InvoiceId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_Project",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "ProjectId",
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceLine_SalesInvoice",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "InvoiceId",
                principalSchema: "erp",
                principalTable: "SalesInvoiceTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_CustTable",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_ProjTable",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "ProjectId",
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoiceTable_SalesOrder",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "SalesOrderId",
                principalSchema: "erp",
                principalTable: "SalesOrder",
                principalColumn: "RecId");
        }
    }
}
