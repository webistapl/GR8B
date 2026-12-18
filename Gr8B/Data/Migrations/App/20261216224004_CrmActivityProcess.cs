using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class CrmActivityProcess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivityTable_Employees_EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivityTable_Employees_OwnerId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivity_ContactPerson",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmActivi__Activ__0CC5D56F",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmActivi__CustI__0BD1B136",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivityTable_CustId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivityTable_EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable");

            // Dawna kolumna cienia EmployeeRecId nie jest szansą: usuwamy ją i dodajemy OpportunityId (baza od zera, bez przenoszenia wartości).
            migrationBuilder.DropColumn(
                name: "EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.AddColumn<long>(
                name: "OpportunityId",
                schema: "erp",
                table: "CrmActivityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CloseReason",
                schema: "erp",
                table: "CrmActivityTable",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ClosedBy",
                schema: "erp",
                table: "CrmActivityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedDate",
                schema: "erp",
                table: "CrmActivityTable",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmActivityTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "erp",
                table: "CrmActivityTable",
                type: "character varying(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                defaultValue: "Planned");

            // xmin (token wersji) to kolumna systemowa PostgreSQL i nie jest tworzona migracją.
            // DataAreaId jest wymagane: migrację stosuje się na pustej tabeli (baza od zera).

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivity_Company_Status_Owner_Date",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "Status", "OwnerId", "ActivityDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_DataAreaId_CustId_ContactPersonRecId",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "CustId", "ContactPersonRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_DataAreaId_OpportunityId",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "OpportunityId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmActivity_Closure",
                schema: "erp",
                table: "CrmActivityTable",
                sql: "(\"Status\" IN ('Planned', 'InProgress') AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) OR (\"Status\" = 'Done' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL) OR (\"Status\" = 'Cancelled' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmActivity_Status",
                schema: "erp",
                table: "CrmActivityTable",
                sql: "\"Status\" IN ('Planned', 'InProgress', 'Done', 'Cancelled')");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivity_Company",
                schema: "erp",
                table: "CrmActivityTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivity_ContactPerson",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "CustId", "ContactPersonRecId" },
                principalSchema: "erp",
                principalTable: "CrmContactPerson",
                principalColumns: new[] { "DataAreaId", "CustAccount", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivity_CustTable",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivity_Opportunity",
                schema: "erp",
                table: "CrmActivityTable",
                columns: new[] { "DataAreaId", "OpportunityId" },
                principalSchema: "erp",
                principalTable: "CrmOpportunityTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmActivi__Activ__0CC5D56F",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ActivityTypeId",
                principalSchema: "erp",
                principalTable: "CrmActivityTypeTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmActivi__Owner__0DB9F9A8",
                schema: "erp",
                table: "CrmActivityTable",
                column: "OwnerId",
                principalSchema: "erp",
                principalTable: "Employees",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivity_Company",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivity_ContactPerson",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivity_CustTable",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmActivity_Opportunity",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmActivi__Activ__0CC5D56F",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmActivi__Owner__0DB9F9A8",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivity_Company_Status_Owner_Date",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivityTable_DataAreaId_CustId_ContactPersonRecId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmActivityTable_DataAreaId_OpportunityId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmActivity_Closure",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmActivity_Status",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "CloseReason",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "ClosedBy",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "ClosedDate",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.DropColumn(
                name: "OpportunityId",
                schema: "erp",
                table: "CrmActivityTable");

            migrationBuilder.AddColumn<long>(
                name: "EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_CustId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "EmployeeRecId");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivityTable_Employees_EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "EmployeeRecId",
                principalSchema: "erp",
                principalTable: "Employees",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivityTable_Employees_OwnerId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "OwnerId",
                principalSchema: "erp",
                principalTable: "Employees",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmActivity_ContactPerson",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ContactPersonRecId",
                principalSchema: "erp",
                principalTable: "CrmContactPerson",
                principalColumn: "RecId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmActivi__Activ__0CC5D56F",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ActivityTypeId",
                principalSchema: "erp",
                principalTable: "CrmActivityTypeTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK__CrmActivi__CustI__0BD1B136",
                schema: "erp",
                table: "CrmActivityTable",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");
        }
    }
}
