using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class SalesFulfillmentReversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesFulfillmentReversal",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    FulfillmentLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReversedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReversedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReversedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesFulfillmentReversal", x => x.RecId);
                    table.CheckConstraint("CK_SalesFulfillmentReversal_Qty", "\"Qty\" > 0");
                    table.CheckConstraint("CK_SalesFulfillmentReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_SalesFulfillmentReversal_Line",
                        column: x => x.FulfillmentLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesFulfillmentLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesFulfillmentReversal_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesFulfillmentReversal_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SalesFulfillmentReversal",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesFulfillmentReversal_Line",
                schema: "erp",
                table: "SalesFulfillmentReversal",
                column: "FulfillmentLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesFulfillmentReversal_Order_RequestKey",
                schema: "erp",
                table: "SalesFulfillmentReversal",
                columns: new[] { "SalesOrderRecId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesFulfillmentReversal",
                schema: "erp");
        }
    }
}
