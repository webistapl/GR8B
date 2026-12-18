using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class SalesOrderConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_SalesOrder_DataAreaId_RecId",
                schema: "erp",
                table: "SalesOrder",
                columns: new[] { "DataAreaId", "RecId" });

            migrationBuilder.CreateTable(
                name: "SalesOrderConfirmation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    SalesOrderRecId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ConfirmedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ConfirmedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectCreated = table.Column<bool>(type: "boolean", nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    SalesOrderNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderConfirmation", x => x.RecId);
                    table.CheckConstraint("CK_SalesOrderConfirmation_Total", "\"TotalAmount\" >= 0");
                    table.CheckConstraint("CK_SalesOrderConfirmation_Version", "\"VersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_SalesOrderConfirmation_Order",
                        columns: x => new { x.DataAreaId, x.SalesOrderRecId },
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderConfirmation_Project",
                        columns: x => new { x.DataAreaId, x.ProjectRecId },
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderConfirmationLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConfirmationRecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ItemName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    SalesPrice = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    TotalLineAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderConfirmationLine", x => x.RecId);
                    table.CheckConstraint("CK_SalesOrderConfirmationLine_Amounts", "\"SalesPrice\" >= 0 AND \"TotalLineAmount\" >= 0");
                    table.CheckConstraint("CK_SalesOrderConfirmationLine_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_SalesOrderConfirmationLine_Confirmation",
                        column: x => x.ConfirmationRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderConfirmation",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderConfirmationLine_OrderLine",
                        column: x => x.SalesOrderLineRecId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderConfirmation_DataAreaId_ProjectRecId",
                schema: "erp",
                table: "SalesOrderConfirmation",
                columns: new[] { "DataAreaId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderConfirmation_DataAreaId_SalesOrderRecId",
                schema: "erp",
                table: "SalesOrderConfirmation",
                columns: new[] { "DataAreaId", "SalesOrderRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderConfirmation_Order_RequestKey",
                schema: "erp",
                table: "SalesOrderConfirmation",
                columns: new[] { "SalesOrderRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderConfirmation_Order_Version",
                schema: "erp",
                table: "SalesOrderConfirmation",
                columns: new[] { "SalesOrderRecId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderConfirmationLine_SalesOrderLineRecId",
                schema: "erp",
                table: "SalesOrderConfirmationLine",
                column: "SalesOrderLineRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderConfirmationLine_Confirmation_Line",
                schema: "erp",
                table: "SalesOrderConfirmationLine",
                columns: new[] { "ConfirmationRecId", "SalesOrderLineRecId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderConfirmationLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrderConfirmation",
                schema: "erp");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SalesOrder_DataAreaId_RecId",
                schema: "erp",
                table: "SalesOrder");
        }
    }
}
