using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class DocumentLineDiscountAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                schema: "erp",
                table: "SalesQuotationVersionLine",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "LineDiscountAmount",
                schema: "erp",
                table: "SalesQuotationLine",
                type: "numeric(18,6)",
                nullable: true,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true,
                oldDefaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesQuotationVersionLine_DiscountAmount",
                schema: "erp",
                table: "SalesQuotationVersionLine",
                sql: "\"DiscountAmount\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesQuotationVersionLine_DiscountAmount",
                schema: "erp",
                table: "SalesQuotationVersionLine");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                schema: "erp",
                table: "SalesQuotationVersionLine");

            migrationBuilder.AlterColumn<decimal>(
                name: "LineDiscountAmount",
                schema: "erp",
                table: "SalesQuotationLine",
                type: "numeric(5,2)",
                nullable: true,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldDefaultValue: 0m);
        }
    }
}
