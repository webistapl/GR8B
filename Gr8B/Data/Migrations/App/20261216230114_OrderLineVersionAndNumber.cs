using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OrderLineVersionAndNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesOrderLine_SalesOrderId",
                schema: "erp",
                table: "SalesOrderLine");

            // xmin (token wersji) to kolumna systemowa PostgreSQL i nie jest tworzona migracją.
            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderLine_Order_LineNumber",
                schema: "erp",
                table: "SalesOrderLine",
                columns: new[] { "SalesOrderId", "LineNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_SalesOrderLine_Order_LineNumber",
                schema: "erp",
                table: "SalesOrderLine");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SalesOrderId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "SalesOrderId");
        }
    }
}
