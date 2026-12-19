using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class WorkOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkOrder",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    WorkOrderNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    PlannedStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedHours = table.Column<decimal>(type: "numeric(9,2)", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrder", x => x.RecId);
                    table.UniqueConstraint("AK_WorkOrder_DataAreaId_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_WorkOrder_Dates", "\"PlannedEnd\" >= \"PlannedStart\"");
                    table.CheckConstraint("CK_WorkOrder_Hours", "\"PlannedHours\" IS NULL OR \"PlannedHours\" >= 0");
                    table.CheckConstraint("CK_WorkOrder_Reason", "\"Status\" NOT IN ('OnHold','Cancelled') OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
                    table.CheckConstraint("CK_WorkOrder_Status", "\"Status\" IN ('Draft','Released','OnHold','Closed','Cancelled')");
                    table.CheckConstraint("CK_WorkOrder_Text", "COALESCE(length(btrim(\"Name\")),0) > 0 AND COALESCE(length(btrim(\"Scope\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_WorkOrder_Project",
                        columns: x => new { x.DataAreaId, x.ProjectRecId },
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrder_Responsible",
                        column: x => x.ResponsibleEmployeeId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrder_SalesOrderLine",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrderStatusChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    FromStatus = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    ToStatus = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderStatusChange", x => x.RecId);
                    table.CheckConstraint("CK_WorkOrderStatusChange_Action", "\"Action\" IN ('Create','Release','Hold','Resume','Cancel','Close')");
                    table.CheckConstraint("CK_WorkOrderStatusChange_Reason", "\"Action\" NOT IN ('Hold','Cancel') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_WorkOrderStatusChange_WorkOrder",
                        column: x => x.WorkOrderRecId,
                        principalSchema: "erp",
                        principalTable: "WorkOrder",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_DataAreaId_ProjectRecId",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "DataAreaId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_Project",
                schema: "erp",
                table: "WorkOrder",
                column: "ProjectRecId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_ResponsibleEmployeeId",
                schema: "erp",
                table: "WorkOrder",
                column: "ResponsibleEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_SalesOrderLineRecId",
                schema: "erp",
                table: "WorkOrder",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_WorkOrder_Company_No",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "DataAreaId", "WorkOrderNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_WorkOrder_Company_RequestKey",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "DataAreaId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderStatusChange_WorkOrder",
                schema: "erp",
                table: "WorkOrderStatusChange",
                column: "WorkOrderRecId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkOrderStatusChange",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkOrder",
                schema: "erp");
        }
    }
}
