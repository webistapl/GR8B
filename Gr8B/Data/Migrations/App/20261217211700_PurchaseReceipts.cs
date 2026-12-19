using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class PurchaseReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PurchOrderReceipt",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    PurchOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    PurchOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    ReceiptDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentRef = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReceivedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReceivedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReceivedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderReceipt", x => x.RecId);
                    table.UniqueConstraint("AK_PurchOrderReceipt_Company_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_PurchOrderReceipt_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_PurchOrderReceipt_Line",
                        column: x => x.PurchOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "PurchOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchOrderReceipt_Order",
                        columns: x => new { x.DataAreaId, x.PurchOrderRecId },
                        principalSchema: "erp",
                        principalTable: "PurchOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrderReceiptReversal",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    ReceiptRecId = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReversedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReversedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReversedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderReceiptReversal", x => x.RecId);
                    table.CheckConstraint("CK_PurchOrderReceiptReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_PurchOrderReceiptReversal_Receipt",
                        columns: x => new { x.DataAreaId, x.ReceiptRecId },
                        principalSchema: "erp",
                        principalTable: "PurchOrderReceipt",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderReceipt_DataAreaId_PurchOrderRecId",
                schema: "erp",
                table: "PurchOrderReceipt",
                columns: new[] { "DataAreaId", "PurchOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderReceipt_Line",
                schema: "erp",
                table: "PurchOrderReceipt",
                column: "PurchOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrderReceipt_Order_RequestKey",
                schema: "erp",
                table: "PurchOrderReceipt",
                columns: new[] { "PurchOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchOrderReceiptReversal_DataAreaId_ReceiptRecId",
                schema: "erp",
                table: "PurchOrderReceiptReversal",
                columns: new[] { "DataAreaId", "ReceiptRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_PurchOrderReceiptReversal_Receipt",
                schema: "erp",
                table: "PurchOrderReceiptReversal",
                column: "ReceiptRecId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PurchOrderReceiptReversal",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PurchOrderReceipt",
                schema: "erp");
        }
    }
}
