using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class QuotationVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesQuotationStatusChange",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    QuotationRecId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    FromStatus = table.Column<long>(type: "bigint", nullable: false),
                    ToStatus = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ActorAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ActorEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationStatusChange", x => x.RecId);
                    table.CheckConstraint("CK_SalesQuotationStatusChange_Action", "\"Action\" IN ('Release','NewRevision','Handover')");
                    table.CheckConstraint("CK_SalesQuotationStatusChange_Version", "\"VersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_SalesQuotationStatusChange_Quotation",
                        columns: x => new { x.DataAreaId, x.QuotationRecId },
                        principalSchema: "erp",
                        principalTable: "SalesQuotationTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationVersion",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    QuotationRecId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ReleasedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleasedByEmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ReleasedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ProfileVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    QuotationNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    QuotationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntilDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    CustAlias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CustName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    CurrencyRecId = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    PaymentTermsId = table.Column<long>(type: "bigint", nullable: true),
                    PaymentTermsName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DeliveryTermsId = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryTermsName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProjectRecId = table.Column<long>(type: "bigint", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    TotalAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    HandoverDate = table.Column<DateOnly>(type: "date", nullable: true),
                    HandoverChannel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    HandoverRecordedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    HandoverRecordedByEmployeeId = table.Column<long>(type: "bigint", nullable: true),
                    HandoverRecordedByAccount = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationVersion", x => x.RecId);
                    table.UniqueConstraint("AK_SalesQuotationVersion_DataAreaId_RecId", x => new { x.DataAreaId, x.RecId });
                    table.CheckConstraint("CK_SalesQuotationVersion_Handover", "(\"HandoverDate\" IS NULL AND \"HandoverChannel\" IS NULL AND \"HandoverRecordedDateTime\" IS NULL AND \"HandoverRecordedByEmployeeId\" IS NULL AND \"HandoverRecordedByAccount\" IS NULL) OR (\"HandoverDate\" IS NOT NULL AND COALESCE(length(btrim(\"HandoverChannel\")),0) > 0 AND \"HandoverRecordedDateTime\" IS NOT NULL AND \"HandoverRecordedByEmployeeId\" IS NOT NULL AND \"HandoverRecordedByAccount\" IS NOT NULL)");
                    table.CheckConstraint("CK_SalesQuotationVersion_Total", "\"TotalAmount\" >= 0");
                    table.CheckConstraint("CK_SalesQuotationVersion_Validity", "\"ValidUntilDate\" >= \"QuotationDate\"");
                    table.CheckConstraint("CK_SalesQuotationVersion_Version", "\"VersionNo\" >= 1");
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersion_Currency",
                        column: x => x.CurrencyRecId,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersion_Customer",
                        columns: x => new { x.DataAreaId, x.CustId },
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersion_Project",
                        columns: x => new { x.DataAreaId, x.ProjectRecId },
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersion_Quotation",
                        columns: x => new { x.DataAreaId, x.QuotationRecId },
                        principalSchema: "erp",
                        principalTable: "SalesQuotationTable",
                        principalColumns: new[] { "DataAreaId", "RecId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationVersionLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VersionRecId = table.Column<long>(type: "bigint", nullable: false),
                    QuotationLineRecId = table.Column<long>(type: "bigint", nullable: false),
                    LineNum = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    ItemCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ItemName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    SalesPrice = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    LineAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    RequestedDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationVersionLine", x => x.RecId);
                    table.CheckConstraint("CK_SalesQuotationVersionLine_Amounts", "\"SalesPrice\" >= 0 AND \"LineAmount\" >= 0");
                    table.CheckConstraint("CK_SalesQuotationVersionLine_Discount", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");
                    table.CheckConstraint("CK_SalesQuotationVersionLine_Qty", "\"Qty\" > 0");
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersionLine_Item",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersionLine_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesQuotationVersionLine_Version",
                        column: x => x.VersionRecId,
                        principalSchema: "erp",
                        principalTable: "SalesQuotationVersion",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationStatusChange_DataAreaId_QuotationRecId",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                columns: new[] { "DataAreaId", "QuotationRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationStatusChange_Quotation_Changed",
                schema: "erp",
                table: "SalesQuotationStatusChange",
                columns: new[] { "QuotationRecId", "ChangedDateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersion_CurrencyRecId",
                schema: "erp",
                table: "SalesQuotationVersion",
                column: "CurrencyRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersion_DataAreaId_CustId",
                schema: "erp",
                table: "SalesQuotationVersion",
                columns: new[] { "DataAreaId", "CustId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersion_DataAreaId_ProjectRecId",
                schema: "erp",
                table: "SalesQuotationVersion",
                columns: new[] { "DataAreaId", "ProjectRecId" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersion_DataAreaId_QuotationRecId",
                schema: "erp",
                table: "SalesQuotationVersion",
                columns: new[] { "DataAreaId", "QuotationRecId" });

            migrationBuilder.CreateIndex(
                name: "UQ_SalesQuotationVersion_Quotation_RequestKey",
                schema: "erp",
                table: "SalesQuotationVersion",
                columns: new[] { "QuotationRecId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesQuotationVersion_Quotation_Version",
                schema: "erp",
                table: "SalesQuotationVersion",
                columns: new[] { "QuotationRecId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersionLine_ItemId",
                schema: "erp",
                table: "SalesQuotationVersionLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationVersionLine_UnitId",
                schema: "erp",
                table: "SalesQuotationVersionLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesQuotationVersionLine_Version_LineNum",
                schema: "erp",
                table: "SalesQuotationVersionLine",
                columns: new[] { "VersionRecId", "LineNum" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesQuotationStatusChange",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesQuotationVersionLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesQuotationVersion",
                schema: "erp");
        }
    }
}
