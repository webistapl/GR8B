using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class ProductionPlanning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductionTemplate",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    BaseQty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionTemplate", x => x.RecId);
                    table.UniqueConstraint("AK_ProductionTemplate_Company_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_ProductionTemplate_BaseQty", "\"BaseQty\" > 0");
                    table.CheckConstraint("CK_ProductionTemplate_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
                    table.CheckConstraint("CK_ProductionTemplate_Version", "\"VersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_ProductionTemplate_Item",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrder",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    OrderNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: true),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    TemplateRecId = table.Column<long>(type: "bigint", nullable: true),
                    PlannedStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    ResponsibleEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrder", x => x.RecId);
                    table.UniqueConstraint("AK_ProductionOrder_Company_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_ProductionOrder_Dates", "\"PlannedEnd\" >= \"PlannedStart\"");
                    table.CheckConstraint("CK_ProductionOrder_Qty", "\"Qty\" > 0");
                    table.CheckConstraint("CK_ProductionOrder_Reason", "\"Status\" <> 'Cancelled' OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
                    table.CheckConstraint("CK_ProductionOrder_Status", "\"Status\" IN ('Created','Planned','Released','Cancelled')");
                    table.ForeignKey(
                        name: "FK_ProductionOrder_Item",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrder_Project",
                        columns: x => new { x.DataAreaId, x.ProjectRecId },
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrder_Responsible",
                        column: x => x.ResponsibleEmployeeId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrder_SalesOrderLine",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrder_Template",
                        columns: x => new { x.DataAreaId, x.TemplateRecId },
                        principalSchema: "erp",
                        principalTable: "ProductionTemplate",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrder_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionTemplateComponent",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TemplateRecId = table.Column<long>(type: "bigint", nullable: false),
                    LineNo = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionTemplateComponent", x => x.RecId);
                    table.CheckConstraint("CK_ProductionTemplateComponent_No", "\"LineNo\" > 0");
                    table.CheckConstraint("CK_ProductionTemplateComponent_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_ProductionTemplateComponent_Item",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionTemplateComponent_Template",
                        column: x => x.TemplateRecId,
                        principalSchema: "erp",
                        principalTable: "ProductionTemplate",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionTemplateComponent_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionTemplateOperation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TemplateRecId = table.Column<long>(type: "bigint", nullable: false),
                    OperationNo = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PlannedHours = table.Column<decimal>(type: "numeric(9,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionTemplateOperation", x => x.RecId);
                    table.CheckConstraint("CK_ProductionTemplateOperation_Hours", "\"PlannedHours\" >= 0");
                    table.CheckConstraint("CK_ProductionTemplateOperation_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
                    table.CheckConstraint("CK_ProductionTemplateOperation_No", "\"OperationNo\" > 0");
                    table.ForeignKey(
                        name: "FK_ProductionTemplateOperation_Template",
                        column: x => x.TemplateRecId,
                        principalSchema: "erp",
                        principalTable: "ProductionTemplate",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrderComponent",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    LineNo = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    QtyRequired = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrderComponent", x => x.RecId);
                    table.CheckConstraint("CK_ProductionOrderComponent_No", "\"LineNo\" > 0");
                    table.CheckConstraint("CK_ProductionOrderComponent_Qty", "\"QtyRequired\" > 0");
                    table.ForeignKey(
                        name: "FK_ProductionOrderComponent_Item",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrderComponent_Order",
                        column: x => x.ProductionOrderRecId,
                        principalSchema: "erp",
                        principalTable: "ProductionOrder",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrderComponent_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrderOperation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    OperationNo = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PlannedHours = table.Column<decimal>(type: "numeric(9,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrderOperation", x => x.RecId);
                    table.CheckConstraint("CK_ProductionOrderOperation_Hours", "\"PlannedHours\" >= 0");
                    table.CheckConstraint("CK_ProductionOrderOperation_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
                    table.CheckConstraint("CK_ProductionOrderOperation_No", "\"OperationNo\" > 0");
                    table.ForeignKey(
                        name: "FK_ProductionOrderOperation_Order",
                        column: x => x.ProductionOrderRecId,
                        principalSchema: "erp",
                        principalTable: "ProductionOrder",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrderStatusChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionOrderRecId = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("PK_ProductionOrderStatusChange", x => x.RecId);
                    table.CheckConstraint("CK_ProductionOrderStatusChange_Action", "\"Action\" IN ('Create','Plan','Release','Cancel')");
                    table.CheckConstraint("CK_ProductionOrderStatusChange_Reason", "\"Action\" <> 'Cancel' OR COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_ProductionOrderStatusChange_Order",
                        column: x => x.ProductionOrderRecId,
                        principalSchema: "erp",
                        principalTable: "ProductionOrder",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_DataAreaId_ProjectRecId",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_DataAreaId_TemplateRecId",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "TemplateRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_ItemId",
                schema: "erp",
                table: "ProductionOrder",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_Project",
                schema: "erp",
                table: "ProductionOrder",
                column: "ProjectRecId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_ResponsibleEmployeeId",
                schema: "erp",
                table: "ProductionOrder",
                column: "ResponsibleEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_SalesLine",
                schema: "erp",
                table: "ProductionOrder",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrder_UnitId",
                schema: "erp",
                table: "ProductionOrder",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOrder_Company_No",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "OrderNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOrder_Company_RequestKey",
                schema: "erp",
                table: "ProductionOrder",
                columns: new[] { "DataAreaId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderComponent_ItemId",
                schema: "erp",
                table: "ProductionOrderComponent",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderComponent_UnitId",
                schema: "erp",
                table: "ProductionOrderComponent",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOrderComponent_Order_No",
                schema: "erp",
                table: "ProductionOrderComponent",
                columns: new[] { "ProductionOrderRecId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionOrderOperation_Order_No",
                schema: "erp",
                table: "ProductionOrderOperation",
                columns: new[] { "ProductionOrderRecId", "OperationNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderStatusChange_Order",
                schema: "erp",
                table: "ProductionOrderStatusChange",
                column: "ProductionOrderRecId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTemplate_ItemId",
                schema: "erp",
                table: "ProductionTemplate",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionTemplate_Company_Item_Version",
                schema: "erp",
                table: "ProductionTemplate",
                columns: new[] { "DataAreaId", "ItemId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTemplateComponent_ItemId",
                schema: "erp",
                table: "ProductionTemplateComponent",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionTemplateComponent_UnitId",
                schema: "erp",
                table: "ProductionTemplateComponent",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionTemplateComponent_Template_No",
                schema: "erp",
                table: "ProductionTemplateComponent",
                columns: new[] { "TemplateRecId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ProductionTemplateOperation_Template_No",
                schema: "erp",
                table: "ProductionTemplateOperation",
                columns: new[] { "TemplateRecId", "OperationNo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionOrderComponent",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionOrderOperation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionOrderStatusChange",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionTemplateComponent",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionTemplateOperation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionOrder",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProductionTemplate",
                schema: "erp");
        }
    }
}
