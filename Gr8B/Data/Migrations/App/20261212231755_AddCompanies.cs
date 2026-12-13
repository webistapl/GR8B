using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class AddCompanies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Company",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    CompanyName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Company", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyMembership",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompanyRecId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    RevokedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyMembership", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CompanyMembership_Company",
                        column: x => x.CompanyRecId,
                        principalSchema: "erp",
                        principalTable: "Company",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Company_DataAreaId",
                schema: "erp",
                table: "Company",
                column: "DataAreaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembership_UserId",
                schema: "erp",
                table: "CompanyMembership",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_CompanyMembership_Company_User",
                schema: "erp",
                table: "CompanyMembership",
                columns: new[] { "CompanyRecId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyMembership",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Company",
                schema: "erp");
        }
    }
}
