using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class WorkExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkExecutionCard",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    WorkOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    CardNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutorEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Hours = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    UnitCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Result = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkExecutionCard", x => x.RecId);
                    table.CheckConstraint("CK_WorkExecutionCard_Hours", "\"Hours\" > 0 AND \"Hours\" <= 24");
                    table.CheckConstraint("CK_WorkExecutionCard_No", "\"CardNo\" >= 1");
                    table.CheckConstraint("CK_WorkExecutionCard_Qty", "(\"Qty\" IS NULL AND \"UnitCode\" IS NULL) OR (\"Qty\" > 0 AND COALESCE(length(btrim(\"UnitCode\")),0) > 0)");
                    table.CheckConstraint("CK_WorkExecutionCard_Reason", "\"Status\" NOT IN ('Rejected','Withdrawn') OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
                    table.CheckConstraint("CK_WorkExecutionCard_Result", "COALESCE(length(btrim(\"Result\")),0) > 0");
                    table.CheckConstraint("CK_WorkExecutionCard_Status", "\"Status\" IN ('Draft','Submitted','Approved','Rejected','Withdrawn')");
                    table.ForeignKey(
                        name: "FK_WorkExecutionCard_Executor",
                        column: x => x.ExecutorEmployeeId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkExecutionCard_WorkOrder",
                        columns: x => new { x.DataAreaId, x.WorkOrderRecId },
                        principalSchema: "erp",
                        principalTable: "WorkOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkExecutionReversal",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CardRecId = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReversedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReversedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReversedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkExecutionReversal", x => x.RecId);
                    table.CheckConstraint("CK_WorkExecutionReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_WorkExecutionReversal_Card",
                        column: x => x.CardRecId,
                        principalSchema: "erp",
                        principalTable: "WorkExecutionCard",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkExecutionReview",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CardRecId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkExecutionReview", x => x.RecId);
                    table.CheckConstraint("CK_WorkExecutionReview_Action", "\"Action\" IN ('Submit','Approve','Reject','Withdraw')");
                    table.CheckConstraint("CK_WorkExecutionReview_Reason", "\"Action\" NOT IN ('Reject','Withdraw') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_WorkExecutionReview_Card",
                        column: x => x.CardRecId,
                        principalSchema: "erp",
                        principalTable: "WorkExecutionCard",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkExecutionCard_DataAreaId_WorkOrderRecId",
                schema: "erp",
                table: "WorkExecutionCard",
                columns: new[] { "DataAreaId", "WorkOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkExecutionCard_ExecutorEmployeeId",
                schema: "erp",
                table: "WorkExecutionCard",
                column: "ExecutorEmployeeId");

            migrationBuilder.CreateIndex(
                name: "UQ_WorkExecutionCard_Order_No",
                schema: "erp",
                table: "WorkExecutionCard",
                columns: new[] { "WorkOrderRecId", "CardNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_WorkExecutionCard_Order_RequestKey",
                schema: "erp",
                table: "WorkExecutionCard",
                columns: new[] { "WorkOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_WorkExecutionReversal_Card",
                schema: "erp",
                table: "WorkExecutionReversal",
                column: "CardRecId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkExecutionReview_Card",
                schema: "erp",
                table: "WorkExecutionReview",
                column: "CardRecId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkExecutionReversal",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkExecutionReview",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkExecutionCard",
                schema: "erp");
        }
    }
}
