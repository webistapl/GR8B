using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OrderRevisionAndRemainder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "QtyCancelled",
                schema: "erp",
                table: "SalesOrderLine",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "SalesOrderRemainderCancellation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    AcceptedQtyAtTime = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ActorAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ActorEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    CancelledDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderRemainderCancellation", x => x.RecId);
                    table.CheckConstraint("CK_SalesOrderRemainderCancellation_Qty", "\"Qty\" > 0");
                    table.CheckConstraint("CK_SalesOrderRemainderCancellation_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_SalesOrderRemainderCancellation_Line",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderRemainderCancellation_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderStatusChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    FromStatus = table.Column<long>(type: "bigint", nullable: false),
                    ToStatus = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ActorAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ActorEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderStatusChange", x => x.RecId);
                    table.CheckConstraint("CK_SalesOrderStatusChange_Action", "\"Action\" IN ('Confirm','Reconfirm','Reopen','RevertRevision')");
                    table.CheckConstraint("CK_SalesOrderStatusChange_Reason", "\"Action\" IN ('Confirm','Reconfirm') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
                    table.ForeignKey(
                        name: "FK_SalesOrderStatusChange_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesOrderLine_QtyCancelled",
                schema: "erp",
                table: "SalesOrderLine",
                sql: "\"QtyCancelled\" >= 0 AND \"QtyCancelled\" <= \"Qty\"");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderRemainderCancellation_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SalesOrderRemainderCancellation",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderRemainderCancellation_Line",
                schema: "erp",
                table: "SalesOrderRemainderCancellation",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderStatusChange_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SalesOrderStatusChange",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderStatusChange_Order_Changed",
                schema: "erp",
                table: "SalesOrderStatusChange",
                columns: new[] { "SalesOrderRecId", "ChangedDateTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderRemainderCancellation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrderStatusChange",
                schema: "erp");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesOrderLine_QtyCancelled",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.DropColumn(
                name: "QtyCancelled",
                schema: "erp",
                table: "SalesOrderLine");
        }
    }
}
