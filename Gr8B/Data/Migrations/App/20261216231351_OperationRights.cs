using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class OperationRights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OperationRightAssignment",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompanyRecId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    RightCode = table.Column<string>(type: "character varying(60)", unicode: false, maxLength: 60, nullable: false),
                    GrantedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GrantedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    RevokedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                    // xmin (token wersji) jest kolumną systemową PostgreSQL i nie jest tworzona migracją.
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationRightAssignment", x => x.RecId);
                    table.CheckConstraint("CK_OperationRightAssignment_Code", "COALESCE(length(btrim(\"RightCode\")),0) > 0");
                    table.CheckConstraint("CK_OperationRightAssignment_Revoke", "(\"RevokedDateTime\" IS NULL AND \"RevokedBy\" IS NULL) OR (\"RevokedDateTime\" IS NOT NULL AND \"RevokedBy\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_OperationRightAssignment_Company",
                        column: x => x.CompanyRecId,
                        principalSchema: "erp",
                        principalTable: "Company",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationRightChangeLog",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kind = table.Column<string>(type: "character varying(12)", unicode: false, maxLength: 12, nullable: false),
                    CompanyRecId = table.Column<long>(type: "bigint", nullable: true),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    RoleName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RightCode = table.Column<string>(type: "character varying(60)", unicode: false, maxLength: 60, nullable: false),
                    Action = table.Column<string>(type: "character varying(8)", unicode: false, maxLength: 8, nullable: false),
                    ActorUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ChangedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationRightChangeLog", x => x.RecId);
                    table.CheckConstraint("CK_OperationRightChangeLog_Action", "\"Action\" IN ('Grant','Revoke')");
                    table.CheckConstraint("CK_OperationRightChangeLog_Kind", "\"Kind\" IN ('Assignment','Matrix')");
                });

            migrationBuilder.CreateTable(
                name: "RoleOperationRight",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RightCode = table.Column<string>(type: "character varying(60)", unicode: false, maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleOperationRight", x => x.RecId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OperationRightAssignment_UserId",
                schema: "erp",
                table: "OperationRightAssignment",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_OperationRightAssignment_Company_User_Right",
                schema: "erp",
                table: "OperationRightAssignment",
                columns: new[] { "CompanyRecId", "UserId", "RightCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperationRightChangeLog_Company_Changed",
                schema: "erp",
                table: "OperationRightChangeLog",
                columns: new[] { "CompanyRecId", "ChangedDateTime" });

            migrationBuilder.CreateIndex(
                name: "UQ_RoleOperationRight_Role_Right",
                schema: "erp",
                table: "RoleOperationRight",
                columns: new[] { "RoleName", "RightCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OperationRightAssignment",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "OperationRightChangeLog",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "RoleOperationRight",
                schema: "erp");
        }
    }
}
