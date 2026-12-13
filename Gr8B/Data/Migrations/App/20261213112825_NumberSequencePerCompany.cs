using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class NumberSequencePerCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Kolumna zachowuje dane; FK do Company odrzuci numeratory ze spolka spoza tabeli Company (np. stare ESL).
            migrationBuilder.RenameColumn(name: "CompanyId", schema: "erp", table: "NumberSequence", newName: "DataAreaId");

            migrationBuilder.CreateIndex(
                name: "UQ_NumberSequence_Company_Code",
                schema: "erp",
                table: "NumberSequence",
                columns: new[] { "DataAreaId", "Code" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_NumberSequence_Format",
                schema: "erp",
                table: "NumberSequence",
                sql: "length(btrim(\"Format\")) > 0 AND \"Format\" ~ '\\{#{3,9}\\}'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_NumberSequence_NextNumber",
                schema: "erp",
                table: "NumberSequence",
                sql: "\"NextNumber\" >= 1");

            migrationBuilder.AddForeignKey(
                name: "FK_NumberSequence_Company",
                schema: "erp",
                table: "NumberSequence",
                column: "DataAreaId",
                principalSchema: "erp",
                principalTable: "Company",
                principalColumn: "DataAreaId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NumberSequence_Company",
                schema: "erp",
                table: "NumberSequence");

            migrationBuilder.DropIndex(
                name: "UQ_NumberSequence_Company_Code",
                schema: "erp",
                table: "NumberSequence");

            migrationBuilder.DropCheckConstraint(
                name: "CK_NumberSequence_Format",
                schema: "erp",
                table: "NumberSequence");

            migrationBuilder.DropCheckConstraint(
                name: "CK_NumberSequence_NextNumber",
                schema: "erp",
                table: "NumberSequence");

            migrationBuilder.RenameColumn(name: "DataAreaId", schema: "erp", table: "NumberSequence", newName: "CompanyId");
        }
    }
}
