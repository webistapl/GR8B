using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class DocumentCreateOperation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentCreateOperation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DataAreaId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", unicode: false, maxLength: 40, nullable: false),
                    AccountId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    OperationToken = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", unicode: false, maxLength: 64, nullable: false),
                    DocumentRecId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentCreateOperation", x => x.RecId);
                    table.CheckConstraint("CK_DocumentCreateOperation_RequestHash", "char_length(\"RequestHash\") = 64");
                    table.ForeignKey(
                        name: "FK_DocumentCreateOperation_Company",
                        column: x => x.DataAreaId,
                        principalSchema: "erp",
                        principalTable: "Company",
                        principalColumn: "DataAreaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_DocumentCreateOperation_Operation",
                schema: "erp",
                table: "DocumentCreateOperation",
                columns: new[] { "DataAreaId", "DocumentType", "AccountId", "OperationToken" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentCreateOperation",
                schema: "erp");
        }
    }
}
