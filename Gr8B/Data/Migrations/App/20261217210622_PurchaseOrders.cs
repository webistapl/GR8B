using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class PurchaseOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "Unit",
                schema: "erp",
                table: "PurchOrderLine",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "QtyOrdered",
                schema: "erp",
                table: "PurchOrderLine",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                schema: "erp",
                table: "PurchOrderLine",
                type: "numeric(19,4)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "LineNumber",
                schema: "erp",
                table: "PurchOrderLine",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "QtyCancelled",
                schema: "erp",
                table: "PurchOrderLine",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<long>(
                name: "VendId",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ProjId",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByAccount",
                schema: "erp",
                table: "PurchOrder",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "CreatedByEmployeeId",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "CurrencyCode",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "DataAreaId",
                schema: "erp",
                table: "PurchOrder",
                type: "character varying(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "RequestKey",
                schema: "erp",
                table: "PurchOrder",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddUniqueConstraint(
                name: "AK_PurchOrder_DataAreaId_RecId",
                schema: "erp",
                table: "PurchOrder",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateTable(
                name: "PurchOrderChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PurchOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    PurchOrderLineRecId = table.Column<long>(type: "bigint", nullable: true),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderChange", x => x.RecId);
                    table.CheckConstraint("CK_PurchOrderChange_Action", "\"Action\" IN ('Reopen','CancelRemainder','CancelDraft')");
                    table.CheckConstraint("CK_PurchOrderChange_Qty", "\"Qty\" IS NULL OR \"Qty\" > 0");
                    table.CheckConstraint("CK_PurchOrderChange_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_PurchOrderChange_Order",
                        column: x => x.PurchOrderRecId,
                        principalSchema: "erp",
                        principalTable: "PurchOrder",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrderConfirmation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    PurchOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ConfirmedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ConfirmedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    VendId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    PurchOrderNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderConfirmation", x => x.RecId);
                    table.CheckConstraint("CK_PurchOrderConfirmation_Version", "\"VersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_PurchOrderConfirmation_Order",
                        columns: x => new { x.DataAreaId, x.PurchOrderRecId },
                        principalSchema: "erp",
                        principalTable: "PurchOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrderConfirmationLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConfirmationRecId = table.Column<long>(type: "bigint", nullable: false),
                    PurchOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ItemName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    SourceSalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderConfirmationLine", x => x.RecId);
                    table.CheckConstraint("CK_PurchOrderConfirmationLine_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_PurchOrderConfirmationLine_Confirmation",
                        column: x => x.ConfirmationRecId,
                        principalSchema: "erp",
                        principalTable: "PurchOrderConfirmation",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchOrderConfirmationLine_Line",
                        column: x => x.PurchOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "PurchOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderLine_ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderLine_Source",
                schema: "erp",
                table: "PurchOrderLine",
                column: "RefSalesOrderLine");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderLine_Unit",
                schema: "erp",
                table: "PurchOrderLine",
                column: "Unit");

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrderLine_Order_Number",
                schema: "erp",
                table: "PurchOrderLine",
                columns: new[] { "PurchOrderId", "LineNumber" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrderLine_Executed",
                schema: "erp",
                table: "PurchOrderLine",
                sql: "\"QtyCancelled\" >= 0 AND COALESCE(\"QtyRecieved\",0) >= 0 AND \"QtyCancelled\" + COALESCE(\"QtyRecieved\",0) <= \"QtyOrdered\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrderLine_Number",
                schema: "erp",
                table: "PurchOrderLine",
                sql: "\"LineNumber\" >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrderLine_Price",
                schema: "erp",
                table: "PurchOrderLine",
                sql: "\"Price\" >= 0 AND \"DiscountAmount\" >= 0 AND \"DiscountPercentage\" BETWEEN 0 AND 100 AND \"TotalAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrderLine_Qty",
                schema: "erp",
                table: "PurchOrderLine",
                sql: "\"QtyOrdered\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrder_CurrencyCode",
                schema: "erp",
                table: "PurchOrder",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrder_DataAreaId_ProjId",
                schema: "erp",
                table: "PurchOrder",
                columns: new[] { "DataAreaId", "ProjId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrder_Project",
                schema: "erp",
                table: "PurchOrder",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrder_VendId",
                schema: "erp",
                table: "PurchOrder",
                column: "VendId");

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrder_Company_Number",
                schema: "erp",
                table: "PurchOrder",
                columns: new[] { "DataAreaId", "PurchOrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrder_Company_RequestKey",
                schema: "erp",
                table: "PurchOrder",
                columns: new[] { "DataAreaId", "RequestKey" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrder_Number",
                schema: "erp",
                table: "PurchOrder",
                sql: "COALESCE(length(btrim(\"PurchOrderId\")),0) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchOrder_Status",
                schema: "erp",
                table: "PurchOrder",
                sql: "\"PurchOrderStatus\" IN (0,1,2,3)");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderChange_Order",
                schema: "erp",
                table: "PurchOrderChange",
                column: "PurchOrderRecId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderConfirmation_DataAreaId_PurchOrderRecId",
                schema: "erp",
                table: "PurchOrderConfirmation",
                columns: new[] { "DataAreaId", "PurchOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrderConfirmation_Order_RequestKey",
                schema: "erp",
                table: "PurchOrderConfirmation",
                columns: new[] { "PurchOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrderConfirmation_Order_Version",
                schema: "erp",
                table: "PurchOrderConfirmation",
                columns: new[] { "PurchOrderRecId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderConfirmationLine_Confirmation",
                schema: "erp",
                table: "PurchOrderConfirmationLine",
                column: "ConfirmationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderConfirmationLine_PurchOrderLineRecId",
                schema: "erp",
                table: "PurchOrderConfirmationLine",
                column: "PurchOrderLineRecId");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrder_Currency",
                schema: "erp",
                table: "PurchOrder",
                column: "CurrencyCode",
                principalSchema: "erp",
                principalTable: "CurrencyTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrder_Project",
                schema: "erp",
                table: "PurchOrder",
                columns: new[] { "DataAreaId", "ProjId" },
                principalSchema: "erp",
                principalTable: "ProjTable",
                principalColumns: new[] { "DataAreaId", "RecId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrder_Vendor",
                schema: "erp",
                table: "PurchOrder",
                column: "VendId",
                principalSchema: "erp",
                principalTable: "VendTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrderLine_Item",
                schema: "erp",
                table: "PurchOrderLine",
                column: "ItemId",
                principalSchema: "erp",
                principalTable: "InventTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrderLine_Order",
                schema: "erp",
                table: "PurchOrderLine",
                column: "PurchOrderId",
                principalSchema: "erp",
                principalTable: "PurchOrder",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrderLine_SourceSalesLine",
                schema: "erp",
                table: "PurchOrderLine",
                column: "RefSalesOrderLine",
                principalSchema: "erp",
                principalTable: "SalesOrderLine",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchOrderLine_Unit",
                schema: "erp",
                table: "PurchOrderLine",
                column: "Unit",
                principalSchema: "erp",
                principalTable: "UnitTable",
                principalColumn: "RecId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrder_Currency",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrder_Project",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrder_Vendor",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrderLine_Item",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrderLine_Order",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrderLine_SourceSalesLine",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchOrderLine_Unit",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropTable(
                name: "PurchOrderChange",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PurchOrderConfirmationLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PurchOrderConfirmation",
                schema: "erp");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrderLine_ItemId",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrderLine_Source",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrderLine_Unit",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropIndex(
                name: "UQ_PurchOrderLine_Order_Number",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrderLine_Executed",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrderLine_Number",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrderLine_Price",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrderLine_Qty",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_PurchOrder_DataAreaId_RecId",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrder_CurrencyCode",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrder_DataAreaId_ProjId",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrder_Project",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "IX_PurchOrder_VendId",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "UQ_PurchOrder_Company_Number",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropIndex(
                name: "UQ_PurchOrder_Company_RequestKey",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrder_Number",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchOrder_Status",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropColumn(
                name: "LineNumber",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropColumn(
                name: "QtyCancelled",
                schema: "erp",
                table: "PurchOrderLine");

            migrationBuilder.DropColumn(
                name: "CreatedByAccount",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropColumn(
                name: "CreatedByEmployeeId",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropColumn(
                name: "DataAreaId",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.DropColumn(
                name: "RequestKey",
                schema: "erp",
                table: "PurchOrder");

            migrationBuilder.AlterColumn<long>(
                name: "Unit",
                schema: "erp",
                table: "PurchOrderLine",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "QtyOrdered",
                schema: "erp",
                table: "PurchOrderLine",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                schema: "erp",
                table: "PurchOrderLine",
                type: "numeric(19,4)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,4)");

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                schema: "erp",
                table: "PurchOrderLine",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "VendId",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "ProjId",
                schema: "erp",
                table: "PurchOrder",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");
        }
    }
}
