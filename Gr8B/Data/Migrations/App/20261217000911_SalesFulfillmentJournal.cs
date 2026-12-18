using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class SalesFulfillmentJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesFulfillment",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    FulfillmentNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ActualDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ConfirmedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ConfirmedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesFulfillment", x => x.RecId);
                    table.CheckConstraint("CK_SalesFulfillment_No", "\"FulfillmentNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_SalesFulfillment_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesFulfillmentLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FulfillmentRecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Kind = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    DeliveryPlace = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ProofReference = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ServiceDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AcceptedByPerson = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesFulfillmentLine", x => x.RecId);
                    table.CheckConstraint("CK_SalesFulfillmentLine_Goods", "\"Kind\" <> 'Goods' OR COALESCE(length(btrim(\"DeliveryPlace\")),0) > 0");
                    table.CheckConstraint("CK_SalesFulfillmentLine_Kind", "\"Kind\" IN ('Goods','Service')");
                    table.CheckConstraint("CK_SalesFulfillmentLine_Qty", "\"Qty\" > 0");
                    table.CheckConstraint("CK_SalesFulfillmentLine_Service", "\"Kind\" <> 'Service' OR (COALESCE(length(btrim(\"ServiceDescription\")),0) > 0 AND COALESCE(length(btrim(\"AcceptedByPerson\")),0) > 0)");
                    table.ForeignKey(
                        name: "FK_SalesFulfillmentLine_Fulfillment",
                        column: x => x.FulfillmentRecId,
                        principalSchema: "erp",
                        principalTable: "SalesFulfillment",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesFulfillmentLine_OrderLine",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesFulfillment_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SalesFulfillment",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesFulfillment_Order_No",
                schema: "erp",
                table: "SalesFulfillment",
                columns: new[] { "SalesOrderRecId", "FulfillmentNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesFulfillment_Order_RequestKey",
                schema: "erp",
                table: "SalesFulfillment",
                columns: new[] { "SalesOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesFulfillmentLine_OrderLine",
                schema: "erp",
                table: "SalesFulfillmentLine",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesFulfillmentLine_Fulfillment_Line",
                schema: "erp",
                table: "SalesFulfillmentLine",
                columns: new[] { "FulfillmentRecId", "SalesOrderLineRecId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesFulfillmentLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesFulfillment",
                schema: "erp");
        }
    }
}
