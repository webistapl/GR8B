using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProductionExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductionOrderStatusChange_Action",
                schema: "erp",
                table: "ProductionOrderStatusChange");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductionOrder_Status",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductionOrderOperation_Order_RecId",
                schema: "erp",
                table: "ProductionOrderOperation",
                columns: new[] { "ProductionOrderRecId", "RecId" });

            migrationBuilder.CreateTable(
                name: "ProductionOperationReport",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    ProductionOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    OperationRecId = table.Column<long>(type: "bigint", nullable: false),
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Hours = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    IsFinal = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReportedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReportedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOperationReport", x => x.RecId);
                    table.UniqueConstraint("AK_ProductionOperationReport_Company_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_ProductionOperationReport_Hours", "\"Hours\" >= 0");
                    table.ForeignKey(
                        name: "FK_ProductionOperationReport_Operation",
                        columns: x => new { x.ProductionOrderRecId, x.OperationRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionOrderOperation",
                        principalColumns: new[] { "ProductionOrderRecId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOperationReport_Order",
                        columns: x => new { x.DataAreaId, x.ProductionOrderRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOutputReport",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    ProductionOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    GoodQty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    ScrapQty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    ScrapReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    SurplusQty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    ReportedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReportedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReportedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DecidedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecidedByEmployeeId = table.Column<long>(type: "bigint", nullable: true),
                    DecidedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOutputReport", x => x.RecId);
                    table.UniqueConstraint("AK_ProductionOutputReport_Company_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_ProductionOutputReport_Decision", "\"Status\" = 'Reported' OR (\"DecidedDateTime\" IS NOT NULL AND \"DecidedByAccount\" IS NOT NULL)");
                    table.CheckConstraint("CK_ProductionOutputReport_Qty", "\"GoodQty\" >= 0 AND \"ScrapQty\" >= 0 AND \"GoodQty\" + \"ScrapQty\" > 0");
                    table.CheckConstraint("CK_ProductionOutputReport_RejectReason", "\"Status\" <> 'Rejected' OR COALESCE(length(btrim(\"DecisionReason\")),0) > 0");
                    table.CheckConstraint("CK_ProductionOutputReport_ScrapReason", "\"ScrapQty\" = 0 OR COALESCE(length(btrim(\"ScrapReason\")),0) > 0");
                    table.CheckConstraint("CK_ProductionOutputReport_Status", "\"Status\" IN ('Reported','Approved','Rejected')");
                    table.CheckConstraint("CK_ProductionOutputReport_Surplus", "\"SurplusQty\" >= 0 AND \"SurplusQty\" <= \"GoodQty\" AND (\"Status\" = 'Approved' OR \"SurplusQty\" = 0)");
                    table.ForeignKey(
                        name: "FK_ProductionOutputReport_Order",
                        columns: x => new { x.DataAreaId, x.ProductionOrderRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionReportReversal",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    OperationReportRecId = table.Column<long>(type: "bigint", nullable: true),
                    OutputReportRecId = table.Column<long>(type: "bigint", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReversedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReversedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReversedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionReportReversal", x => x.RecId);
                    table.CheckConstraint("CK_ProductionReportReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.CheckConstraint("CK_ProductionReportReversal_Target", "(\"OperationReportRecId\" IS NULL) <> (\"OutputReportRecId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ProductionReportReversal_Operation",
                        columns: x => new { x.DataAreaId, x.OperationReportRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionOperationReport",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionReportReversal_Output",
                        columns: x => new { x.DataAreaId, x.OutputReportRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionOutputReport",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductionOrderStatusChange_Action",
                schema: "erp",
                table: "ProductionOrderStatusChange",
                sql: "\"Action\" IN ('Create','Plan','Release','Start','Complete','Close','Cancel')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductionOrder_Status",
                schema: "erp",
                table: "ProductionOrder",
                sql: "\"Status\" IN ('Created','Planned','Released','Started','Completed','Closed','Cancelled')");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperationReport_DataAreaId_ProductionOrderRecId",
                schema: "erp",
                table: "ProductionOperationReport",
                columns: new[] { "DataAreaId", "ProductionOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperationReport_Operation",
                schema: "erp",
                table: "ProductionOperationReport",
                column: "OperationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperationReport_ProductionOrderRecId_OperationRec~",
                schema: "erp",
                table: "ProductionOperationReport",
                columns: new[] { "ProductionOrderRecId", "OperationRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOperationReport_Order_RequestKey",
                schema: "erp",
                table: "ProductionOperationReport",
                columns: new[] { "ProductionOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOutputReport_DataAreaId_ProductionOrderRecId",
                schema: "erp",
                table: "ProductionOutputReport",
                columns: new[] { "DataAreaId", "ProductionOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOutputReport_Order_RequestKey",
                schema: "erp",
                table: "ProductionOutputReport",
                columns: new[] { "ProductionOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportReversal_DataAreaId_OperationReportRecId",
                schema: "erp",
                table: "ProductionReportReversal",
                columns: new[] { "DataAreaId", "OperationReportRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportReversal_DataAreaId_OutputReportRecId",
                schema: "erp",
                table: "ProductionReportReversal",
                columns: new[] { "DataAreaId", "OutputReportRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionReportReversal_Operation",
                schema: "erp",
                table: "ProductionReportReversal",
                column: "OperationReportRecId",
                unique: true,
                filter: "\"OperationReportRecId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionReportReversal_Output",
                schema: "erp",
                table: "ProductionReportReversal",
                column: "OutputReportRecId",
                unique: true,
                filter: "\"OutputReportRecId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionReportReversal",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionOperationReport",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionOutputReport",
                schema: "erp");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductionOrderStatusChange_Action",
                schema: "erp",
                table: "ProductionOrderStatusChange");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductionOrderOperation_Order_RecId",
                schema: "erp",
                table: "ProductionOrderOperation");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductionOrder_Status",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductionOrderStatusChange_Action",
                schema: "erp",
                table: "ProductionOrderStatusChange",
                sql: "\"Action\" IN ('Create','Plan','Release','Cancel')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductionOrder_Status",
                schema: "erp",
                table: "ProductionOrder",
                sql: "\"Status\" IN ('Created','Planned','Released','Cancelled')");
        }
    }
}
