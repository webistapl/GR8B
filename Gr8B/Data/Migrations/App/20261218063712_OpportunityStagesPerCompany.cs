using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OpportunityStagesPerCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunityStageHistory_FromStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunityStageHistory_ToStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropForeignKey(
                name: "FK__CrmOpport__Stage__2685A772",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_StageId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityStageHistory_FromStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityStageHistory_ToStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            // Słownik etapów staje się słownikiem spółki. Dotychczasowy słownik globalny obowiązywał każdą spółkę,
            // więc jego wiersze kopiujemy do każdej istniejącej spółki (te same nazwy, kolejność i aktywność),
            // a wiersze bez spółki usuwamy. Szanse i historia muszą być puste: przeniesienie ich etapów wymagałoby
            // zgadywania, dlatego migracja wtedy odmawia, zamiast przepinać dane.
            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmOpportunityStageTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: true);

            migrationBuilder.Sql(@"DO $$ BEGIN
                IF EXISTS (SELECT 1 FROM erp.""CrmOpportunityTable"") OR EXISTS (SELECT 1 FROM erp.""CrmOpportunityStageHistory"") THEN
                    RAISE EXCEPTION 'Szanse lub historia etapów wskazują globalne etapy; przed migracją przypisz je ręcznie do etapów spółki albo użyj pustej bazy.';
                END IF; END $$;");

            migrationBuilder.Sql(@"INSERT INTO erp.""CrmOpportunityStageTable""
                    (""DataAreaId"", ""Name"", ""Sequence"", ""IsDefault"", ""IsActive"", ""CreatedDateTime"", ""CreatedBy"", ""ModifiedDateTime"", ""ModifiedBy"")
                SELECT c.""DataAreaId"", s.""Name"", s.""Sequence"", s.""IsDefault"", s.""IsActive"", s.""CreatedDateTime"", s.""CreatedBy"", s.""ModifiedDateTime"", s.""ModifiedBy""
                FROM erp.""CrmOpportunityStageTable"" s
                CROSS JOIN erp.""Company"" c
                WHERE s.""DataAreaId"" IS NULL;
                DELETE FROM erp.""CrmOpportunityStageTable"" WHERE ""DataAreaId"" IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmOpportunityStageTable",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldUnicode: false,
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CrmOpportunityStage_DataAreaId_RecId",
                schema: "erp",
                table: "CrmOpportunityStageTable",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_StageId",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "StageId" });

            migrationBuilder.CreateIndex(
                name: "UQ_CrmOpportunityStage_Company_Name",
                schema: "erp",
                table: "CrmOpportunityStageTable",
                columns: new[] { "DataAreaId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_DataAreaId_FromStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                columns: new[] { "DataAreaId", "FromStageId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_DataAreaId_ToStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                columns: new[] { "DataAreaId", "ToStageId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunityStageHistory_FromStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                columns: new[] { "DataAreaId", "FromStageId" },
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunityStageHistory_ToStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                columns: new[] { "DataAreaId", "ToStageId" },
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunityStage_Company",
                schema: "erp",
                table: "CrmOpportunityStageTable",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunity_Stage",
                schema: "erp",
                table: "CrmOpportunityTable",
                columns: new[] { "DataAreaId", "StageId" },
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunityStageHistory_FromStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunityStageHistory_ToStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunityStage_Company",
                schema: "erp",
                table: "CrmOpportunityStageTable");

            migrationBuilder.DropForeignKey(
                name: "FK_CrmOpportunity_Stage",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityTable_DataAreaId_StageId",
                schema: "erp",
                table: "CrmOpportunityTable");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CrmOpportunityStage_DataAreaId_RecId",
                schema: "erp",
                table: "CrmOpportunityStageTable");

            migrationBuilder.DropIndex(
                name: "UQ_CrmOpportunityStage_Company_Name",
                schema: "erp",
                table: "CrmOpportunityStageTable");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityStageHistory_DataAreaId_FromStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropIndex(
                name: "IX_CrmOpportunityStageHistory_DataAreaId_ToStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "CrmOpportunityStageTable");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StageId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_FromStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "FromStageId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageHistory_ToStageId",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "ToStageId");

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunityStageHistory_FromStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "FromStageId",
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CrmOpportunityStageHistory_ToStage",
                schema: "erp",
                table: "CrmOpportunityStageHistory",
                column: "ToStageId",
                principalSchema: "erp",
                principalTable: "CrmOpportunityStageTable",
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
    }
}
