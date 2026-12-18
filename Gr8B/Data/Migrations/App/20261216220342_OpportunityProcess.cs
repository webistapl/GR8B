using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OpportunityProcess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Szansa dostaje spółkę, wymaganego klienta, etap i odpowiedzialnego. Dotychczasowe wiersze nie mają tych danych
            // (poprzednie modele szans nie miały UI ani spółki), więc migracja odmawia zamiast zgadywać spółkę lub klienta.
            migrationBuilder.Sql(@"DO $$ BEGIN
                IF EXISTS (SELECT 1 FROM erp.""CrmOpportunityTable"") THEN
                    RAISE EXCEPTION 'CrmOpportunityTable zawiera wiersze bez spółki; przed migracją przenieś je ręcznie albo użyj pustej bazy.';
                END IF; END $$;");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_ContactPerson",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__CustI__249D5F00",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Respo__286DEFE4",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Stage__2685A772",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Statu__2779CBAB",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStatusTable",
                schema: "erp");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_CustId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmContactPerson_DataAreaId_CustAccount",
                schema: "erp",
                table: "CrmContactPerson");

            // Wynik jest teraz stałym kodem Outcome, a nie słownikiem po RecId; StatusId znika, waluta jest nową kolumną.
            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_StatusId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "StatusId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.AddColumn<long>(
                name: "CurrencyId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_CurrencyId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "CurrencyId");

            migrationBuilder.RenameColumn(
                name: "CloseDate",
                schema: "erp",
                table: "CrmOpportunityTable",
                newName: "ExpectedCloseDate");

            migrationBuilder.AlterColumn<long>(
                name: "StageId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ResponsibleId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "CustId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CloseReason",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ClosedBy",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ClosedDate",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "character varying(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                defaultValue: "Open");

            migrationBuilder.AddColumn<int>(
                name: "Probability",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // xmin (token wersji) jest kolumną systemową PostgreSQL i nie jest tworzona migracją.

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CrmOpportunity_DataAreaId_RecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CrmContactPerson_Company_Cust_RecId",
                schema: "erp",
                table: "CrmContactPerson",
                columns: new[] { "DataAreaId", "CustAccount", "RecId" });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStageHistory",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    OpportunityId = table.Column<long>(type: "bigint", nullable: false),
                    FromStageId = table.Column<long>(type: "bigint", nullable: true),
                    ToStageId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ChangedBy = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmOpportunityStageHistory", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmOpportunityStageHistory_Company",
                        column: x => x.DataAreaId,
                        principalSchema: "erp",
                        principalTable: "Company",
                        principalColumn: "DataAreaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmOpportunityStageHistory_FromStage",
                        column: x => x.FromStageId,
                        principalSchema: "erp",
                        principalTable: "CrmOpportunityStageTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmOpportunityStageHistory_Opportunity",
                        columns: x => new { x.DataAreaId, x.OpportunityId },
                        principalSchema: "erp",
                        principalTable: "CrmOpportunityTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmOpportunityStageHistory_ToStage",
                        column: x => x.ToStageId,
                        principalSchema: "erp",
                        principalTable: "CrmOpportunityStageTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunity_Company_Outcome_Responsible",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "Outcome", "ResponsibleId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_CustId_ContactPersonRecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "CustId", "ContactPersonRecId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_AmountCurrency",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "\"EstRevenue\" IS NULL OR (\"EstRevenue\" >= 0 AND \"CurrencyId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "(\"Outcome\" = 'Open' AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) OR (\"Outcome\" = 'Won' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL) OR (\"Outcome\" IN ('Lost', 'Cancelled') AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_Outcome",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "\"Outcome\" IN ('Open', 'Won', 'Lost', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CrmOpportunity_Probability",
                schema: "erp",
                table: "CrmOpportunityTable",
                sql: "\"Probability\" IS NULL OR (\"Probability\" BETWEEN 0 AND 100)");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_FromStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "FromStageId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_Opportunity",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                columns: new[] { "DataAreaId", "OpportunityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_ToStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "ToStageId");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_Company",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_ContactPerson",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "CustId", "ContactPersonRecId" },
                principalSchema: "erp",
                principalTable: "CrmContactPerson",
                principalColumns: new[] { "DataAreaId", "CustAccount", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_Currency",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "CurrencyId",
                principalSchema: "erp",
                principalTable: "CurrencyTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_CustTable",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "CustId" },
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__Respo__286DEFE4",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ResponsibleId",
                principalSchema: "erp",
                principalTable: "Employees",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__Stage__2685A772",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StageId",
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_Company",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_ContactPerson",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_Currency",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_CustTable",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Respo__286DEFE4",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Stage__2685A772",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStageHistory",
                schema: "erp");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CrmOpportunity_DataAreaId_RecId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunity_Company_Outcome_Responsible",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_CustId_ContactPersonRecId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_AmountCurrency",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_Closure",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_Outcome",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CrmOpportunity_Probability",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CrmContactPerson_Company_Cust_RecId",
                schema: "erp",
                table: "CrmContactPerson");

            migrationBuilder.DropColumn(
                name: "CloseReason",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "ClosedBy",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "ClosedDate",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "Outcome",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "Probability",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.RenameColumn(
                name: "ExpectedCloseDate",
                schema: "erp",
                table: "CrmOpportunityTable",
                newName: "CloseDate");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_CurrencyId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.AddColumn<long>(
                name: "StatusId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StatusId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StatusId");

            migrationBuilder.AlterColumn<long>(
                name: "StageId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "ResponsibleId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "CustId",
                schema: "erp",
                table: "CrmOpportunityTable",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStatusTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF04FBE795", x => x.RecId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_CustId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_DataAreaId_CustAccount",
                schema: "erp",
                table: "CrmContactPerson",
                columns: new[] { "DataAreaId", "CustAccount" });

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_ContactPerson",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ContactPersonRecId",
                principalSchema: "erp",
                principalTable: "CrmContactPerson",
                principalColumn: "RecId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__CustI__249D5F00",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "CustId",
                principalSchema: "erp",
                principalTable: "CustTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__Respo__286DEFE4",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ResponsibleId",
                principalSchema: "erp",
                principalTable: "Employees",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__Stage__2685A772",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StageId",
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumn: "RecId");

            migrationBuilder.AddForeignKey(
                name: "FK__CrmOpport__Statu__2779CBAB",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StatusId",
                principalSchema: "erp",
                principalTable: "CrmOpportunityStatusTable",
                principalColumn: "RecId");
        }
    }
}
