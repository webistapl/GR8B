using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class SettlementDraft : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SettlementDraft",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    DraftNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    ConfirmationVersionNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    ProposedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SettlementDraft", x => x.RecId);
                    table.CheckConstraint("CK_SettlementDraft_Status", "\"Status\" IN ('Draft','Cancelled')");
                    table.CheckConstraint("CK_SettlementDraft_Version", "\"ConfirmationVersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_SettlementDraft_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SettlementDraftLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DraftRecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    FulfillmentLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    SalesPrice = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(9,4)", nullable: false),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SettlementDraftLine", x => x.RecId);
                    table.CheckConstraint("CK_SettlementDraftLine_Discount", "\"DiscountPercentage\" BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_SettlementDraftLine_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_SettlementDraftLine_Draft",
                        column: x => x.DraftRecId,
                        principalSchema: "erp",
                        principalTable: "SettlementDraft",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SettlementDraftLine_FulfillmentLine",
                        column: x => x.FulfillmentLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesFulfillmentLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SettlementDraftLine_OrderLine",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraft_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SettlementDraft",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraft_Order",
                schema: "erp",
                table: "SettlementDraft",
                column: "SalesOrderRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_SettlementDraft_Company_Number",
                schema: "erp",
                table: "SettlementDraft",
                columns: new[] { "DataAreaId", "DraftNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SettlementDraft_Order_RequestKey",
                schema: "erp",
                table: "SettlementDraft",
                columns: new[] { "SalesOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_Fulfillment",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "FulfillmentLineRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SettlementDraftLine_SalesOrderLineRecId",
                schema: "erp",
                table: "SettlementDraftLine",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_SettlementDraftLine_Draft_Fulfillment",
                schema: "erp",
                table: "SettlementDraftLine",
                columns: new[] { "DraftRecId", "FulfillmentLineRecId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SettlementDraftLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SettlementDraft",
                schema: "erp");
        }
    }
}
