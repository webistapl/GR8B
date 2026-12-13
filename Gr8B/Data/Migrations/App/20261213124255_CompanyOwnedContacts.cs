using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class CompanyOwnedContacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmContactPerson_CustTable",
                schema: "erp",
                table: "CrmContactPerson");

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmContactPerson",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");
            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_DataAreaId_CustAccount",
                schema: "erp",
                table: "CrmContactPerson",
                columns: new[] { "DataAreaId", "CustAccount" });

            migrationBuilder.AddForeignKey(
                name: "FK_CrmContactPerson_Company",
                schema: "erp",
                table: "CrmContactPerson",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmContactPerson_CustTable",
                schema: "erp",
                table: "CrmContactPerson",
                columns: new[] { "DataAreaId", "CustAccount" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmContactPerson_Company",
                schema: "erp",
                table: "CrmContactPerson");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmContactPerson_CustTable",
                schema: "erp",
                table: "CrmContactPerson");

            migrationBuilder.DropIndex(
                name: "IX_CrmContactPerson_DataAreaId_CustAccount",
                schema: "erp",
                table: "CrmContactPerson");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmContactPerson");
            migrationBuilder.AddForeignKey(
                name: "FK_CrmContactPerson_CustTable",
                schema: "erp",
                table: "CrmContactPerson",
                column: "CustAccount",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
