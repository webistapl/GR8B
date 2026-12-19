using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProjectPhases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhaseBeforeHold",
                schema: "erp",
                table: "ProjTable",
                type: "character varying(20)",
                unicode: false,
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhaseCode",
                schema: "erp",
                table: "ProjTable",
                type: "character varying(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "CREATED");

            // Istniejące projekty z potwierdzonym zamówieniem są w realizacji; pozostałe zostają w fazie Utworzony.
            migrationBuilder.Sql(@"UPDATE erp.""ProjTable"" p SET ""PhaseCode"" = 'IN_PROGRESS'
WHERE EXISTS (SELECT 1 FROM erp.""SalesOrderConfirmation"" c WHERE c.""ProjectRecId"" = p.""RecId"" AND c.""DataAreaId"" = p.""DataAreaId"");");

            migrationBuilder.CreateTable(
                name: "ProjectPhaseChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    FromPhase = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    ToPhase = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsException = table.Column<bool>(type: "boolean", nullable: false),
                    OpenIssues = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectPhaseChange", x => x.RecId);
                    table.CheckConstraint("CK_ProjectPhaseChange_Exception", "NOT \"IsException\" OR (\"ToPhase\" = 'CLOSED' AND \"Reason\" IS NOT NULL)");
                    table.CheckConstraint("CK_ProjectPhaseChange_FromPhase", "\"FromPhase\" IN ('CREATED','IN_PROGRESS','EXECUTED','CLOSED','ON_HOLD','CANCELLED')");
                    table.CheckConstraint("CK_ProjectPhaseChange_ToPhase", "\"ToPhase\" IN ('CREATED','IN_PROGRESS','EXECUTED','CLOSED','ON_HOLD','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_ProjectPhaseChange_Project",
                        columns: x => new { x.DataAreaId, x.ProjectRecId },
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjTable_PhaseBeforeHold",
                schema: "erp",
                table: "ProjTable",
                sql: "(\"PhaseCode\" = 'ON_HOLD' AND \"PhaseBeforeHold\" IS NOT NULL AND \"PhaseBeforeHold\" IN ('CREATED','IN_PROGRESS','EXECUTED')) OR (\"PhaseCode\" <> 'ON_HOLD' AND \"PhaseBeforeHold\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjTable_PhaseCode",
                schema: "erp",
                table: "ProjTable",
                sql: "\"PhaseCode\" IN ('CREATED','IN_PROGRESS','EXECUTED','CLOSED','ON_HOLD','CANCELLED')");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPhaseChange_DataAreaId_ProjectRecId",
                schema: "erp",
                table: "ProjectPhaseChange",
                columns: new[] { "DataAreaId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_ProjectPhaseChange_Project_RequestKey",
                schema: "erp",
                table: "ProjectPhaseChange",
                columns: new[] { "ProjectRecId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectPhaseChange",
                schema: "erp");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjTable_PhaseBeforeHold",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjTable_PhaseCode",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropColumn(
                name: "PhaseBeforeHold",
                schema: "erp",
                table: "ProjTable");

            migrationBuilder.DropColumn(
                name: "PhaseCode",
                schema: "erp",
                table: "ProjTable");
        }
    }
}
