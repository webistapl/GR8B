using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class WorkOrderProductionSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ProductionOperationRecId",
                schema: "erp",
                table: "WorkOrder",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProductionOrderRecId",
                schema: "erp",
                table: "WorkOrder",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductionOrder_DataAreaId_RecId_ProjectRecId",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "RecId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_DataAreaId_ProductionOrderRecId_ProjectRecId",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "DataAreaId", "ProductionOrderRecId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_ProductionOperation",
                schema: "erp",
                table: "WorkOrder",
                column: "ProductionOperationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrder_ProductionOrderRecId_ProductionOperationRecId",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "ProductionOrderRecId", "ProductionOperationRecId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkOrder_ProductionSource",
                schema: "erp",
                table: "WorkOrder",
                sql: "(\"ProductionOrderRecId\" IS NULL) = (\"ProductionOperationRecId\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkOrder_SingleSource",
                schema: "erp",
                table: "WorkOrder",
                sql: "\"SalesOrderLineRecId\" IS NULL OR \"ProductionOrderRecId\" IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkOrder_ProductionOperation",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "ProductionOrderRecId", "ProductionOperationRecId" },
                principalSchema: "erp",
                principalTable: "ProductionOrderOperation",
                principalColumns: new[] { "ProductionOrderRecId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkOrder_ProductionOrder",
                schema: "erp",
                table: "WorkOrder",
                columns: new[] { "DataAreaId", "ProductionOrderRecId", "ProjectRecId" },
                principalSchema: "erp",
                principalTable: "ProductionOrder",
                principalColumns: new[] { "DataAreaId", "RecId", "ProjectRecId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkOrder_ProductionOperation",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkOrder_ProductionOrder",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrder_DataAreaId_ProductionOrderRecId_ProjectRecId",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrder_ProductionOperation",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrder_ProductionOrderRecId_ProductionOperationRecId",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkOrder_ProductionSource",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkOrder_SingleSource",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductionOrder_DataAreaId_RecId_ProjectRecId",
                schema: "erp",
                table: "ProductionOrder");

            migrationBuilder.DropColumn(
                name: "ProductionOperationRecId",
                schema: "erp",
                table: "WorkOrder");

            migrationBuilder.DropColumn(
                name: "ProductionOrderRecId",
                schema: "erp",
                table: "WorkOrder");
        }
    }
}
