using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Gr8B.Data.Migrations.App
{
    /// <inheritdoc />
    public partial class InitialPostgreSqlBusiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "erp");

            migrationBuilder.CreateSequence<int>(
                name: "AttachmentSequence",
                schema: "erp",
                minValue: 1L,
                maxValue: 999999L,
                cyclic: true);

            migrationBuilder.CreateTable(
                name: "AttachmentCategory",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CategoryCode = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    CategoryName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsSystem = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentCategory", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "AttachmentFileType",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MimeType = table.Column<string>(type: "character varying(100)", unicode: false, maxLength: 100, nullable: false),
                    FileExtension = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    IsImage = table.Column<bool>(type: "boolean", nullable: false),
                    MaxAllowedSizeKB = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentFileType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntityId = table.Column<long>(type: "bigint", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ChangeType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ChangeDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ChangedBy = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChangeDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OldValues = table.Column<string>(type: "text", nullable: true),
                    NewValues = table.Column<string>(type: "text", nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "BillOfMaterials",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__BillOfMa__360414DFEDF8F0C8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "BOMLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BOMId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<int>(type: "integer", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__BOMLine__360414DF69887798", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyConfiguration",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ViewRecordNum = table.Column<int>(type: "integer", nullable: false),
                    tempDir = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ReportFontName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ReportFontSize = table.Column<int>(type: "integer", nullable: true),
                    AdminEmail = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ReportListFontName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    ReportListFontSize = table.Column<int>(type: "integer", nullable: true),
                    SelectedRecordColor = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyConfiguration", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyInfo",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompanyName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CompanyAddressStreet = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CompanyAddressCity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CompanyAddressZIP = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CompanyPhone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CompanyEmail = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CompanyWebPage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    NIP = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    REGON = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CompanyBankAccount = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyInfo", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ContractTypeDictionary",
                schema: "erp",
                columns: table => new
                {
                    ContractTypeId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Contract__68A61565CD7FCE4A", x => x.ContractTypeId);
                });

            migrationBuilder.CreateTable(
                name: "CountryTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CountryName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CountryAlias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountryTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmActivityTypeTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmActiv__360414DF83503487", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmDepartmentTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DepartmentName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmDepar__360414DF9F917AF8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmLeadStatusTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmLeadS__360414DF83715132", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStageTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF557E756D", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStatusTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF04FBE795", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmPositionTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PositionName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmPosit__360414DF7224CFDA", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CurrencyTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CurrencyCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    CurrencyName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurrencyTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CustomerTypeTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Customer__360414DFE7776BF8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryTerms",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DeliveryTermCode = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: true),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IncotermsVersion = table.Column<string>(type: "character varying(50)", unicode: false, maxLength: 50, nullable: true),
                    IsFreightPaidBySeller = table.Column<bool>(type: "boolean", nullable: true),
                    IsInsuranceIncluded = table.Column<bool>(type: "boolean", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    DefaultShippingMethod = table.Column<string>(type: "character varying(50)", unicode: false, maxLength: 50, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Delivery__360414DF46601054", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "DocumentType",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    Module = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    WorkflowType = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: true),
                    FinancialImpact = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    IconName = table.Column<string>(type: "character varying(50)", unicode: false, maxLength: 50, nullable: true),
                    ColorCode = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentType", x => x.RecId);
                    table.UniqueConstraint("AK_DocumentType_TypeCode", x => x.TypeCode);
                });

            migrationBuilder.CreateTable(
                name: "InventBatchTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BatchName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventBatchTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventDimTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true),
                    PalletId = table.Column<long>(type: "bigint", nullable: true),
                    SiteId = table.Column<long>(type: "bigint", nullable: true),
                    SerialId = table.Column<long>(type: "bigint", nullable: true),
                    PackingModeId = table.Column<long>(type: "bigint", nullable: true),
                    WMSLocationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryDim", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventGroupTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InventGroupAlias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    InventGroupName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventGroupTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventLocationTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LocationId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LocationName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    SiteId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventLocationTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventPalletTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PalletId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PalletName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventPalletTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventSerialTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SerialId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SerialName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventSerialTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventSiteTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SiteId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SiteName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventSiteTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventTypeTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__InventTy__360414DF756882CE", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLineStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLineStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLineType",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsTaxable = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDiscountAllowed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    AccountingCategory = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLineType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsFinal = table.Column<bool>(type: "boolean", nullable: false),
                    WorkflowOrder = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceType",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Locations",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LocationCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LocationName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Country = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Locations", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Logs",
                schema: "erp",
                columns: table => new
                {
                    LogId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Level = table.Column<string>(type: "text", unicode: false, nullable: false),
                    CallSite = table.Column<string>(type: "text", unicode: false, nullable: false),
                    Type = table.Column<string>(type: "text", unicode: false, nullable: false),
                    Message = table.Column<string>(type: "text", unicode: false, nullable: false),
                    StackTrace = table.Column<string>(type: "text", unicode: false, nullable: false),
                    InnerException = table.Column<string>(type: "text", unicode: false, nullable: false),
                    AdditionalInfo = table.Column<string>(type: "text", unicode: false, nullable: false),
                    LoggedOnDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_logs", x => x.LogId);
                });

            migrationBuilder.CreateTable(
                name: "MenuItems",
                schema: "erp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Url = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<int>(type: "integer", nullable: true),
                    OrderPosition = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    RequiredRole = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    MenuGroup = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsHeader = table.Column<bool>(type: "boolean", nullable: false),
                    CollapseTarget = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IconColor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, defaultValue: "text-white")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItems_MenuItems",
                        column: x => x.ParentId,
                        principalSchema: "erp",
                        principalTable: "MenuItems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NumberSequence",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CompanyId = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Format = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NextNumber = table.Column<int>(type: "integer", nullable: false),
                    LastReset = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ResetAnnually = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__NumberSe__360414DF53227BF2", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "OrderTypeTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__OrderTyp__360414DF95D97C94", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentMethod",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MethodCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    MethodName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    PaymentTerm = table.Column<int>(type: "integer", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMethod", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentScheduleStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentScheduleStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentTermsTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PaymentT__360414DF166FE4BC", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PriorityLevel",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Priority__360414DF99C68520", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdIssue",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProdOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IssueDate = table.Column<DateTime>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    IssuedBy = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdIssu__360414DF313A3493", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdIssueLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IssueId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    WarehouseId = table.Column<int>(type: "integer", nullable: true),
                    LocationId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdIssu__360414DFF3CC43F7", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdOrder",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProdOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedUser = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletionPercent = table.Column<double>(type: "double precision", nullable: true, defaultValue: 0.0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdOrde__33C3ADBF63BBE0BF", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdOrderComponent",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProdOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyRequired = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    QtyIssued = table.Column<decimal>(type: "numeric(18,3)", nullable: true, defaultValue: 0m),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    WarehouseId = table.Column<long>(type: "bigint", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdOrde__360414DFD3E2D287", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectPhase",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectP__360414DFE2AAF2EF", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectPrioryty",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectP__360414DF5518837A", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectS__360414DFD7DB7EC8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTags",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TagName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectT__360414DFA880D97E", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjGroup",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GroupId = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    GroupName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GroupType = table.Column<long>(type: "bigint", nullable: true),
                    WorkerResponsible = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BudgetAmount = table.Column<decimal>(type: "numeric(32,16)", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjGroup", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjType",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrder",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PurchOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    VendId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConfirmedDeliveryDate = table.Column<DateTime>(type: "date", nullable: true),
                    DeliveryDate = table.Column<DateTime>(type: "date", nullable: true),
                    PurchOrderStatus = table.Column<int>(type: "integer", nullable: false),
                    Memo = table.Column<string>(type: "text", nullable: true),
                    ProjId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrder", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrderLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PurchOrderId = table.Column<long>(type: "bigint", nullable: false),
                    RefSalesOrderLine = table.Column<long>(type: "bigint", nullable: true),
                    ItemId = table.Column<int>(type: "integer", nullable: false),
                    QtyOrdered = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    DeliveryDate = table.Column<DateTime>(type: "date", nullable: true),
                    ConfirmDate = table.Column<DateTime>(type: "date", nullable: true),
                    Price = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    Unit = table.Column<long>(type: "bigint", nullable: true),
                    QtyRecieved = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    PurchOrderLineStatus = table.Column<int>(type: "integer", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderLine", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "RiskLevel",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RiskLeve__360414DFEF137CE9", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Route",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Route__360414DFFD91694D", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesCategory",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SalesCategoryId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SalesCategoryName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsDisabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesCategory", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesGroup",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SalesGroupId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SalesGroupName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    SalesGroupDescription = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesGroup", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusId = table.Column<byte>(type: "smallint", nullable: false),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusId = table.Column<byte>(type: "smallint", nullable: false),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Skills",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SkillCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SkillName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Skills", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "TaxCompliance",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ComplianceCode = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    ComplianceName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TaxRate = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    IsReverseCharge = table.Column<bool>(type: "boolean", nullable: false),
                    IsEU = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxCompliance", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "TaxGroup",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TaxGroupCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    TaxGroupName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TaxRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    TaxType = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsReverseCharge = table.Column<bool>(type: "boolean", nullable: false),
                    IsEU = table.Column<bool>(type: "boolean", nullable: false),
                    GLAccount = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxGroup", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "UnitTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UnitId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UnitName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "VendTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VendAlias = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    VendName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NIP = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ZIP = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Street = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    City = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Country = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VendTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "wmsInventLocationTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wmsLocationId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    wmsLocationName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wmsInventLocationTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenter",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    WorkCenterGroupId = table.Column<int>(type: "integer", nullable: true),
                    CalendarId = table.Column<long>(type: "bigint", nullable: true),
                    CapacityPerHour = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CostCategoryId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleWorker = table.Column<long>(type: "bigint", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF560D5F76", x => x.RecId);
                },
                comment: "Główne centra robocze");

            migrationBuilder.CreateTable(
                name: "WorkCenterGroup",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CostCategoryId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF9D352EC7", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CustTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustAlias = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CustName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NIP = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ZIP = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Street = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    City = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Country = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CustomerTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CustTable_CustomerType",
                        column: x => x.CustomerTypeId,
                        principalSchema: "erp",
                        principalTable: "CustomerTypeTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InventTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ItemId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Length = table.Column<double>(type: "double precision", nullable: true),
                    Width = table.Column<double>(type: "double precision", nullable: true),
                    Height = table.Column<double>(type: "double precision", nullable: true),
                    Weight = table.Column<double>(type: "double precision", nullable: true),
                    PackQty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    PalletQty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Price = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    EAN = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ItemName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    VendorId = table.Column<long>(type: "bigint", nullable: false),
                    InventGroupId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CurrencyId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 11L),
                    InventTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_InventTable_InventType",
                        column: x => x.InventTypeId,
                        principalSchema: "erp",
                        principalTable: "InventTypeTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EmployeeCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "character varying(102)", maxLength: 102, nullable: true, computedColumnSql: "btrim(\"LastName\") || ', ' || btrim(\"FirstName\")", stored: true),
                    Gender = table.Column<string>(type: "character(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    HireDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TerminationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PositionId = table.Column<long>(type: "bigint", nullable: true),
                    DepartmentId = table.Column<long>(type: "bigint", nullable: true),
                    ManagerId = table.Column<long>(type: "bigint", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true),
                    Email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Mobile = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_Employees_Locations",
                        column: x => x.LocationId,
                        principalSchema: "erp",
                        principalTable: "Locations",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "TaxGroupDetail",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TaxGroupId = table.Column<long>(type: "bigint", nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    CountryCode = table.Column<string>(type: "character varying(3)", unicode: false, maxLength: 3, nullable: true),
                    RegionCode = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: true),
                    ItemCategory = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxGroupDetail", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_TaxGroupDetail_TaxGroup",
                        column: x => x.TaxGroupId,
                        principalSchema: "erp",
                        principalTable: "TaxGroup",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterCalendar",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    IsWorkingDay = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF182CE222", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterCalendar_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalSchema: "erp",
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterCapability",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    OperationTypeId = table.Column<int>(type: "integer", nullable: false),
                    EfficiencyFactor = table.Column<decimal>(type: "numeric(5,2)", nullable: true, defaultValueSql: "1.00"),
                    SetupTime = table.Column<decimal>(type: "numeric(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF222E58E8", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterCapability_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalSchema: "erp",
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterResource",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    ResourceType = table.Column<int>(type: "integer", nullable: false),
                    ResourceCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Capacity = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414FF6F40A875", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterResource_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalSchema: "erp",
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "RouteOperation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RouteId = table.Column<long>(type: "bigint", nullable: false),
                    OperationNum = table.Column<int>(type: "integer", nullable: false),
                    WorkCenterId = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    StandardHours = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    SetupHours = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    WorkCenterGroupId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RouteOpe__360414DF36386A03", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_RouteOperation_WorkCenterGroup",
                        column: x => x.WorkCenterId,
                        principalSchema: "erp",
                        principalTable: "WorkCenterGroup",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmContactPerson",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustAccount = table.Column<long>(type: "bigint", nullable: false),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FullName = table.Column<string>(type: "character varying(201)", maxLength: 201, nullable: false, computedColumnSql: "\"FirstName\" || ' ' || \"LastName\"", stored: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Position = table.Column<long>(type: "bigint", nullable: true),
                    Department = table.Column<long>(type: "bigint", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsMainContact = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmConta__360414DF60657B69", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_CustTable",
                        column: x => x.CustAccount,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_Department",
                        column: x => x.Department,
                        principalSchema: "erp",
                        principalTable: "CrmDepartmentTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_Position",
                        column: x => x.Position,
                        principalSchema: "erp",
                        principalTable: "CrmPositionTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CrmLeadTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LeadName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ContactPerson = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: false),
                    ConvertedToCustId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmLeadT__360414DF2566486B", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__CrmLeadTa__Conve__174363E2",
                        column: x => x.ConvertedToCustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmLeadTa__Statu__164F3FA9",
                        column: x => x.StatusId,
                        principalSchema: "erp",
                        principalTable: "CrmLeadStatusTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "EmployeeContracts",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ContractType = table.Column<int>(type: "integer", nullable: false),
                    ContractNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Salary = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    WorkingHours = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeContracts", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_EmployeeContracts_Employees",
                        column: x => x.EmployeeId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "EmployeeSkills",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    SkillId = table.Column<long>(type: "bigint", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: true),
                    CertificationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpirationDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeSkills", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_EmployeeSkills_Employees",
                        column: x => x.EmployeeId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_EmployeeSkills_Skills",
                        column: x => x.SkillId,
                        principalSchema: "erp",
                        principalTable: "Skills",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProjName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ProjStatus = table.Column<long>(type: "bigint", nullable: true),
                    ProjType = table.Column<long>(type: "bigint", nullable: true),
                    ProjGroupId = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    ManagerId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator menedżera projektu - powiązany z tabelą Employees"),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ModifiedBy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ProjPriority = table.Column<long>(type: "bigint", nullable: true, defaultValue: 0L),
                    BudgetAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    ActualAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CustId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator klienta - powiązany z tabelą CustTable"),
                    VendId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator dostawcy/wykonawcy - powiązany z tabelą VendTable"),
                    PhaseId = table.Column<long>(type: "bigint", nullable: true),
                    RiskLevelId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator poziomu ryzyka projektu - powiązany z tabelą RiskLevel"),
                    ProgressPercent = table.Column<int>(type: "integer", nullable: true),
                    ParentProjId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProjTable_Currency",
                        column: x => x.CurrencyCode,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_CustTable",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_Employees_Manager",
                        column: x => x.ManagerId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ParentProj",
                        column: x => x.ParentProjId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjGroup",
                        column: x => x.ProjGroupId,
                        principalSchema: "erp",
                        principalTable: "ProjGroup",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjType",
                        column: x => x.ProjType,
                        principalSchema: "erp",
                        principalTable: "ProjType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectPhase",
                        column: x => x.PhaseId,
                        principalSchema: "erp",
                        principalTable: "ProjectPhase",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectPriority",
                        column: x => x.ProjPriority,
                        principalSchema: "erp",
                        principalTable: "ProjectPrioryty",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectStatus",
                        column: x => x.ProjStatus,
                        principalSchema: "erp",
                        principalTable: "ProjectStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_RiskLevel",
                        column: x => x.RiskLevelId,
                        principalSchema: "erp",
                        principalTable: "RiskLevel",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_VendTable",
                        column: x => x.VendId,
                        principalSchema: "erp",
                        principalTable: "VendTable",
                        principalColumn: "RecId");
                },
                comment: "Tabela główna projektów - zawiera wszystkie podstawowe informacje o projektach");

            migrationBuilder.CreateTable(
                name: "SalesAgreementStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusId = table.Column<byte>(type: "smallint", nullable: false),
                    StatusCode = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementStatus", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementStatus_Employees_CreatedByNavigationRecId",
                        column: x => x.CreatedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementStatus_Employees_ModifiedByNavigationRecId",
                        column: x => x.ModifiedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderLineStatus",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatusId = table.Column<string>(type: "character varying(10)", unicode: false, maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    AllowCancel = table.Column<bool>(type: "boolean", nullable: false),
                    AllowEdit = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByNavigationRecId = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLineStatus", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrderLineStatus_Employees_CreatedByNavigationRecId",
                        column: x => x.CreatedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesOrderLineStatus_Employees_ModifiedByNavigationRecId",
                        column: x => x.ModifiedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ShippingMethodTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Shipping__360414DFF21CD04D", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ShippingMethodTable_Employees_CreatedByNavigationRecId",
                        column: x => x.CreatedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ShippingMethodTable_Employees_ModifiedByNavigationRecId",
                        column: x => x.ModifiedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProdOrderLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProdOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OperationNum = table.Column<int>(type: "integer", nullable: false),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PlannedHours = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    ActualHours = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    CompletedQty = table.Column<decimal>(type: "numeric(18,3)", nullable: true, defaultValue: 0m),
                    WorkCenterResourceId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdOrde__360414DFDA683EC7", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProdOrderLine_WorkCenterResource",
                        column: x => x.WorkCenterResourceId,
                        principalSchema: "erp",
                        principalTable: "WorkCenterResource",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmActivityTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ActivityDate = table.Column<DateTime>(type: "date", nullable: false),
                    OwnerId = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonRecId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    EmployeeRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmActiv__360414DFDE62AD2B", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmActivityTable_Employees_EmployeeRecId",
                        column: x => x.EmployeeRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_CrmActivityTable_Employees_OwnerId",
                        column: x => x.OwnerId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmActivity_ContactPerson",
                        column: x => x.ContactPersonRecId,
                        principalSchema: "erp",
                        principalTable: "CrmContactPerson",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__CrmActivi__Activ__0CC5D56F",
                        column: x => x.ActivityTypeId,
                        principalSchema: "erp",
                        principalTable: "CrmActivityTypeTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmActivi__CustI__0BD1B136",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: true),
                    LeadId = table.Column<long>(type: "bigint", nullable: true),
                    EstRevenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    CloseDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StageId = table.Column<long>(type: "bigint", nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF9A0B288E", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmOpportunity_ContactPerson",
                        column: x => x.ContactPersonRecId,
                        principalSchema: "erp",
                        principalTable: "CrmContactPerson",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__CrmOpport__CustI__249D5F00",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__LeadI__25918339",
                        column: x => x.LeadId,
                        principalSchema: "erp",
                        principalTable: "CrmLeadTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Respo__286DEFE4",
                        column: x => x.ResponsibleId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Stage__2685A772",
                        column: x => x.StageId,
                        principalSchema: "erp",
                        principalTable: "CrmOpportunityStageTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Statu__2779CBAB",
                        column: x => x.StatusId,
                        principalSchema: "erp",
                        principalTable: "CrmOpportunityStatusTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjActivities",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ActivityId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<long>(type: "bigint", nullable: false),
                    Priority = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjActivities", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProjActivities_ProjTable",
                        column: x => x.ProjId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectAttachments",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    UploadedBy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UploadedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectA__360414DF14A81328", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__ProjectAt__ProjI__1D114BD1",
                        column: x => x.ProjId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectDocumentRelation",
                schema: "erp",
                columns: table => new
                {
                    RelationId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    DocumentId = table.Column<long>(type: "bigint", nullable: false),
                    RelationRole = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: false),
                    FinancialWeight = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    IsCriticalPath = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    PlannedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ActualDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true, defaultValue: "ACTIVE"),
                    CustomAttributes = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDocumentRelation", x => x.RelationId);
                    table.ForeignKey(
                        name: "FK_ProjectDocumentRelation_DocumentType",
                        column: x => x.DocumentType,
                        principalSchema: "erp",
                        principalTable: "DocumentType",
                        principalColumn: "TypeCode");
                    table.ForeignKey(
                        name: "FK_ProjectDocumentRelation_Project",
                        column: x => x.ProjectId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectTagLink",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    TagId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectT__360414DF2C7446A1", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__ProjectTa__ProjI__1758727B",
                        column: x => x.ProjId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__ProjectTa__TagId__184C96B4",
                        column: x => x.TagId,
                        principalSchema: "erp",
                        principalTable: "ProjectTags",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrder",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false, comment: "Autonumer")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SalesOrderId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Identyfikator"),
                    Description = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "Opis do zamówienia"),
                    CustId = table.Column<long>(type: "bigint", nullable: true, comment: "Id odbiorcy z optimy"),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP", comment: "Data utworzenia"),
                    CreatedUser = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderStatus = table.Column<long>(type: "bigint", nullable: false),
                    ExtSalesOrderId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ProjId = table.Column<long>(type: "bigint", nullable: true),
                    ExpectedShipDate = table.Column<DateTime>(type: "date", nullable: true),
                    PaymentTermsId = table.Column<long>(type: "bigint", nullable: true),
                    ShippingMethodId = table.Column<long>(type: "bigint", nullable: true),
                    TotalAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: true, defaultValue: 0m),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: true),
                    SalesRepId = table.Column<long>(type: "bigint", nullable: false),
                    OrderTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrder", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrder_Currency",
                        column: x => x.CurrencyCode,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_Customer",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_OrderType",
                        column: x => x.OrderTypeId,
                        principalSchema: "erp",
                        principalTable: "OrderTypeTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_ProjTable",
                        column: x => x.ProjId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_SalesRep",
                        column: x => x.SalesRepId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_Status",
                        column: x => x.SalesOrderStatus,
                        principalSchema: "erp",
                        principalTable: "SalesOrderStatus",
                        principalColumn: "RecId");
                },
                comment: "Zamówienia produktów");

            migrationBuilder.CreateTable(
                name: "WorkCard",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ProdOrderId = table.Column<long>(type: "bigint", nullable: true),
                    ProdOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    WorkCenterResourceId = table.Column<long>(type: "bigint", nullable: true),
                    WorkerId = table.Column<long>(type: "bigint", nullable: false),
                    PlannedStart = table.Column<DateTime>(type: "date", nullable: true),
                    PlannedEnd = table.Column<DateTime>(type: "date", nullable: true),
                    ActualStart = table.Column<DateTime>(type: "date", nullable: true),
                    ActualEnd = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Priority = table.Column<int>(type: "integer", nullable: true),
                    QtyPlanned = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    QtyCompleted = table.Column<decimal>(type: "numeric(18,3)", nullable: true, defaultValue: 0m),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__B00EF5F5DDB07368", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCard_ProdOrder",
                        column: x => x.ProdOrderId,
                        principalSchema: "erp",
                        principalTable: "ProdOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_WorkCard_ProdOrderLine",
                        column: x => x.ProdOrderLineId,
                        principalSchema: "erp",
                        principalTable: "ProdOrderLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_WorkCard_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalSchema: "erp",
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesInvoiceTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InvoiceId = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    InvoiceType = table.Column<long>(type: "bigint", nullable: true),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    SalesQuotationId = table.Column<long>(type: "bigint", nullable: true),
                    SalesAgreementId = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryNoteId = table.Column<long>(type: "bigint", nullable: true),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    ShipToId = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonId = table.Column<long>(type: "bigint", nullable: true),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true, defaultValue: 0m),
                    OutstandingAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    DiscountTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: true, defaultValue: 0m),
                    InvoiceStatus = table.Column<long>(type: "bigint", nullable: true),
                    PaymentStatus = table.Column<long>(type: "bigint", nullable: true),
                    ApprovalStatus = table.Column<long>(type: "bigint", nullable: true),
                    IsPosted = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    IsExported = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    CostCenterId = table.Column<long>(type: "bigint", nullable: true),
                    IsElectronic = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    EInvoiceGuid = table.Column<Guid>(type: "uuid", nullable: true),
                    FiscalizationId = table.Column<string>(type: "character varying(50)", unicode: false, maxLength: 50, nullable: true),
                    TaxCompliance = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<long>(type: "bigint", nullable: true),
                    PostedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    InternalComments = table.Column<string>(type: "text", nullable: true),
                    AttachmentsCount = table.Column<int>(type: "integer", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesInvoiceTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_CustTable",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_InvoiceStatus",
                        column: x => x.InvoiceStatus,
                        principalSchema: "erp",
                        principalTable: "InvoiceStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_InvoiceType",
                        column: x => x.InvoiceType,
                        principalSchema: "erp",
                        principalTable: "InvoiceType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_PaymentStatus",
                        column: x => x.PaymentStatus,
                        principalSchema: "erp",
                        principalTable: "PaymentStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_ProjTable",
                        column: x => x.ProjectId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_TaxCompliance",
                        column: x => x.TaxCompliance,
                        principalSchema: "erp",
                        principalTable: "TaxCompliance",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuotationId = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    QuotationDate = table.Column<DateTime>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    SalesQuotationStatus = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "0"),
                    ValidUntilDate = table.Column<DateTime>(type: "date", nullable: false),
                    PaymentTerms = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryTermsId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_CurrencyTable",
                        column: x => x.CurrencyCode,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_CustTable",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_DeliveryTerms",
                        column: x => x.DeliveryTermsId,
                        principalSchema: "erp",
                        principalTable: "DeliveryTerms",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_PaymentTermsTable",
                        column: x => x.PaymentTerms,
                        principalSchema: "erp",
                        principalTable: "PaymentTermsTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_ProjTable",
                        column: x => x.ProjectId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_SalesQuotationStatus",
                        column: x => x.SalesQuotationStatus,
                        principalSchema: "erp",
                        principalTable: "SalesQuotationStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotation_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotation_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardDowntime",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReasonCode = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsPlanned = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__1887C0146C4F1789", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardDowntime_WorkCard",
                        column: x => x.WorkCardId,
                        principalSchema: "erp",
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardMaterialUsage",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyUsed = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    BatchNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    WarehouseId = table.Column<long>(type: "bigint", nullable: true),
                    Confirmed = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF90875746", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardMaterialUsage_WorkCard",
                        column: x => x.WorkCardId,
                        principalSchema: "erp",
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardOperation",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    OperationType = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    StandardTime = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    ActualTime = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    ResultCode = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CompletedBy = table.Column<long>(type: "bigint", nullable: true),
                    CompletionDate = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF78266E14", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardOperation_WorkCard",
                        column: x => x.WorkCardId,
                        principalSchema: "erp",
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardQualityCheck",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    CheckType = table.Column<int>(type: "integer", nullable: false),
                    CheckResult = table.Column<int>(type: "integer", nullable: true),
                    InspectorId = table.Column<long>(type: "bigint", nullable: true),
                    CheckDate = table.Column<DateTime>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    DocumentReference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF00904AEB", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardQualityCheck_WorkCard",
                        column: x => x.WorkCardId,
                        principalSchema: "erp",
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardStatusHistory",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    OldStatus = table.Column<int>(type: "integer", nullable: true),
                    NewStatus = table.Column<int>(type: "integer", nullable: false),
                    ChangeDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ChangedBy = table.Column<long>(type: "bigint", nullable: false),
                    Comments = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF0650E3B8", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardStatusHistory_WorkCard",
                        column: x => x.WorkCardId,
                        principalSchema: "erp",
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InvoiceAttachments",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    AttachmentNumber = table.Column<string>(type: "character varying(30)", unicode: false, maxLength: 30, nullable: true),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FileTypeId = table.Column<long>(type: "bigint", nullable: false),
                    FileSizeKB = table.Column<int>(type: "integer", nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StorageSystem = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    CategoryId = table.Column<long>(type: "bigint", nullable: true),
                    IsSigned = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    SignatureDate = table.Column<DateTime>(type: "date", nullable: true),
                    SignatureUserId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: true, defaultValue: 1),
                    IsCurrentVersion = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    UploadedBy = table.Column<long>(type: "bigint", nullable: false),
                    UploadedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Checksum = table.Column<string>(type: "character varying(64)", unicode: false, maxLength: 64, nullable: true),
                    AttachmentCategoryRecId = table.Column<long>(type: "bigint", nullable: true),
                    AttachmentFileTypeRecId = table.Column<long>(type: "bigint", nullable: true),
                    SalesInvoiceTableRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceAttachments", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_AttachmentCategory_AttachmentCategoryRec~",
                        column: x => x.AttachmentCategoryRecId,
                        principalSchema: "erp",
                        principalTable: "AttachmentCategory",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_AttachmentFileType_AttachmentFileTypeRec~",
                        column: x => x.AttachmentFileTypeRecId,
                        principalSchema: "erp",
                        principalTable: "AttachmentFileType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_SalesInvoiceTable_SalesInvoiceTableRecId",
                        column: x => x.SalesInvoiceTableRecId,
                        principalSchema: "erp",
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InvoicePaymentSchedule",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    ScheduleNumber = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    StatusId = table.Column<long>(type: "bigint", nullable: false),
                    PaidDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PaymentMethodId = table.Column<long>(type: "bigint", nullable: true),
                    ActualAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    BankTransactionRef = table.Column<string>(type: "character varying(50)", unicode: false, maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoicePaymentSchedule", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_PaymentMethod",
                        column: x => x.PaymentMethodId,
                        principalSchema: "erp",
                        principalTable: "PaymentMethod",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_PaymentScheduleStatus",
                        column: x => x.StatusId,
                        principalSchema: "erp",
                        principalTable: "PaymentScheduleStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_SalesInvoice",
                        column: x => x.InvoiceId,
                        principalSchema: "erp",
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SalesAgreementTable",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AgreementId = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false),
                    AgreementDate = table.Column<DateTime>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    AgreementStatus = table.Column<long>(type: "bigint", nullable: false),
                    ValidFromDate = table.Column<DateTime>(type: "date", nullable: false),
                    ValidToDate = table.Column<DateTime>(type: "date", nullable: false),
                    PaymentTerms = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryTermsId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    SalesQuotationId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_AgreementStatus",
                        column: x => x.AgreementStatus,
                        principalSchema: "erp",
                        principalTable: "SalesAgreementStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_CurrencyTable",
                        column: x => x.CurrencyCode,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_CustTable",
                        column: x => x.CustId,
                        principalSchema: "erp",
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_DeliveryTerms",
                        column: x => x.DeliveryTermsId,
                        principalSchema: "erp",
                        principalTable: "DeliveryTerms",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_Employees_CreatedByNavigationRecId",
                        column: x => x.CreatedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_Employees_ModifiedByNavigationRecId",
                        column: x => x.ModifiedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_PaymentTermsTable",
                        column: x => x.PaymentTerms,
                        principalSchema: "erp",
                        principalTable: "PaymentTermsTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_ProjTable",
                        column: x => x.ProjectId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_SalesQuotation",
                        column: x => x.SalesQuotationId,
                        principalSchema: "erp",
                        principalTable: "SalesQuotationTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuotationId = table.Column<long>(type: "bigint", nullable: false),
                    LineNum = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SalesQty = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    SalesPrice = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    LineDiscountAmount = table.Column<decimal>(type: "numeric(5,2)", nullable: true, defaultValue: 0m),
                    LineDiscountPercent = table.Column<decimal>(type: "numeric(5,2)", nullable: true, defaultValue: 0m),
                    LineAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    RequestedDate = table.Column<DateTime>(type: "date", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_InventTable",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_SalesQuotation",
                        column: x => x.QuotationId,
                        principalSchema: "erp",
                        principalTable: "SalesQuotationTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_UnitTable",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesAgreementLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AgreementId = table.Column<long>(type: "bigint", nullable: false),
                    LineNum = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "numeric(5,2)", nullable: true, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: true, defaultValue: 0m),
                    LineAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TaxGroup = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateTime>(type: "date", nullable: true),
                    EndDate = table.Column<DateTime>(type: "date", nullable: true),
                    MinOrderQty = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    MaxOrderQty = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    DeliveryLeadTime = table.Column<int>(type: "integer", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedByNavigationRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_Employees_CreatedByNavigationRecId",
                        column: x => x.CreatedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_Employees_ModifiedByNavigationRecId",
                        column: x => x.ModifiedByNavigationRecId,
                        principalSchema: "erp",
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_InventTable",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_SalesAgreement",
                        column: x => x.AgreementId,
                        principalSchema: "erp",
                        principalTable: "SalesAgreementTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_UnitTable",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyOrdered = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    CompletionDate = table.Column<DateTime>(type: "date", nullable: true),
                    OrderedDate = table.Column<DateTime>(type: "date", nullable: true),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    CompletionPercent = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    CustItemId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    SalesLineStatus = table.Column<int>(type: "integer", nullable: true),
                    PurchOrderStatus = table.Column<int>(type: "integer", nullable: true),
                    ProdTransStatus = table.Column<int>(type: "integer", nullable: true),
                    InventGroupId = table.Column<long>(type: "bigint", nullable: true),
                    SalesCategoryId = table.Column<long>(type: "bigint", nullable: true),
                    DiscountAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    TotalLineAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: true, defaultValue: 0m),
                    SalesPrice = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    TaxAmount = table.Column<decimal>(type: "numeric(19,4)", nullable: true),
                    WarehouseId = table.Column<long>(type: "bigint", nullable: true),
                    BatchNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    SerialNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    ClosedDate = table.Column<DateTime>(type: "date", nullable: true),
                    ClosedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    QuotationLineId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_InventGroup",
                        column: x => x.InventGroupId,
                        principalSchema: "erp",
                        principalTable: "InventGroupTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_InventTable",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesCategory",
                        column: x => x.SalesCategoryId,
                        principalSchema: "erp",
                        principalTable: "SalesCategory",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalSchema: "erp",
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesQuotationLine",
                        column: x => x.QuotationLineId,
                        principalSchema: "erp",
                        principalTable: "SalesQuotationLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesInvoiceLine",
                schema: "erp",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    LineTypeId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DetailedDescription = table.Column<string>(type: "text", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    CurrencyId = table.Column<long>(type: "bigint", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: true, defaultValue: 1m),
                    DiscountPercent = table.Column<decimal>(type: "numeric(5,2)", nullable: true, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: true, defaultValue: 0m),
                    NetAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TaxGroupId = table.Column<long>(type: "bigint", nullable: true),
                    LineStatusId = table.Column<long>(type: "bigint", nullable: false),
                    DeliveryNoteId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    CostCenterId = table.Column<long>(type: "bigint", nullable: true),
                    GLAccount = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: true),
                    IsManualEntry = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesInvoiceLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Currency",
                        column: x => x.CurrencyId,
                        principalSchema: "erp",
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_InventTable",
                        column: x => x.ItemId,
                        principalSchema: "erp",
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_InvoiceLineType",
                        column: x => x.LineTypeId,
                        principalSchema: "erp",
                        principalTable: "InvoiceLineType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_LineStatus",
                        column: x => x.LineStatusId,
                        principalSchema: "erp",
                        principalTable: "InvoiceLineStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Project",
                        column: x => x.ProjectId,
                        principalSchema: "erp",
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_SalesInvoice",
                        column: x => x.InvoiceId,
                        principalSchema: "erp",
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_SalesOrderLine",
                        column: x => x.SalesOrderLineId,
                        principalSchema: "erp",
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_TaxGroup",
                        column: x => x.TaxGroupId,
                        principalSchema: "erp",
                        principalTable: "TaxGroup",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Unit",
                        column: x => x.UnitId,
                        principalSchema: "erp",
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateIndex(
                name: "UQ_AttachmentCategory_Code",
                schema: "erp",
                table: "AttachmentCategory",
                column: "CategoryCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_AttachmentFileType_Code",
                schema: "erp",
                table: "AttachmentFileType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ChangeDate",
                schema: "erp",
                table: "AuditLogs",
                column: "ChangeDate",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ChangedBy",
                schema: "erp",
                table: "AuditLogs",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Entity",
                schema: "erp",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_ActivityTypeId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ActivityTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_CustId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_EmployeeRecId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "EmployeeRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_OwnerId",
                schema: "erp",
                table: "CrmActivityTable",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_CustAccount",
                schema: "erp",
                table: "CrmContactPerson",
                column: "CustAccount");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_Department",
                schema: "erp",
                table: "CrmContactPerson",
                column: "Department");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_Position",
                schema: "erp",
                table: "CrmContactPerson",
                column: "Position");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeadTable_ConvertedToCustId",
                schema: "erp",
                table: "CrmLeadTable",
                column: "ConvertedToCustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeadTable_StatusId",
                schema: "erp",
                table: "CrmLeadTable",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_ContactPersonRecId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_CustId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_LeadId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "LeadId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_ResponsibleId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StageId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StatusId",
                schema: "erp",
                table: "CrmOpportunityTable",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UQ__Customer__3E1CDC7C10EA81A3",
                schema: "erp",
                table: "CustomerTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustTable_CustomerTypeId",
                schema: "erp",
                table: "CustTable",
                column: "CustomerTypeId");

            migrationBuilder.CreateIndex(
                name: "UQ__Delivery__874D4E021ECC1034",
                schema: "erp",
                table: "DeliveryTerms",
                column: "DeliveryTermCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_DocumentType_Code",
                schema: "erp",
                table: "DocumentType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeContracts_EmployeeId",
                schema: "erp",
                table: "EmployeeContracts",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_DepartmentId",
                schema: "erp",
                table: "Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_IsActive",
                schema: "erp",
                table: "Employees",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_LocationId",
                schema: "erp",
                table: "Employees",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_ManagerId",
                schema: "erp",
                table: "Employees",
                column: "ManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_PositionId",
                schema: "erp",
                table: "Employees",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "UQ_Employees_EmployeeCode",
                schema: "erp",
                table: "Employees",
                column: "EmployeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSkills_EmployeeId",
                schema: "erp",
                table: "EmployeeSkills",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSkills_SkillId",
                schema: "erp",
                table: "EmployeeSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_Currency",
                schema: "erp",
                table: "InventTable",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_CurrencyId",
                schema: "erp",
                table: "InventTable",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_InventGroupId",
                schema: "erp",
                table: "InventTable",
                column: "InventGroupId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_ItemId",
                schema: "erp",
                table: "InventTable",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_VendorId",
                schema: "erp",
                table: "InventTable",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_InventTable_InventTypeId",
                schema: "erp",
                table: "InventTable",
                column: "InventTypeId");

            migrationBuilder.CreateIndex(
                name: "PK_InventTable",
                schema: "erp",
                table: "InventTable",
                column: "RecId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ItemId",
                schema: "erp",
                table: "InventTable",
                column: "ItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__InventTy__3E1CDC7C5BF44B7F",
                schema: "erp",
                table: "InventTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_AttachmentCategoryRecId",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "AttachmentCategoryRecId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_AttachmentFileTypeRecId",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "AttachmentFileTypeRecId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_Category",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_FileType",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "FileTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_InvoiceId",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_SalesInvoiceTableRecId",
                schema: "erp",
                table: "InvoiceAttachments",
                column: "SalesInvoiceTableRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceLineStatus_Code",
                schema: "erp",
                table: "InvoiceLineStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceLineType_Code",
                schema: "erp",
                table: "InvoiceLineType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_DueDate",
                schema: "erp",
                table: "InvoicePaymentSchedule",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_InvoiceId",
                schema: "erp",
                table: "InvoicePaymentSchedule",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_PaymentMethodId",
                schema: "erp",
                table: "InvoicePaymentSchedule",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_Status",
                schema: "erp",
                table: "InvoicePaymentSchedule",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceStatus_Code",
                schema: "erp",
                table: "InvoiceStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceType_Code",
                schema: "erp",
                table: "InvoiceType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Locations_LocationCode",
                schema: "erp",
                table: "Locations",
                column: "LocationCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_IsActive",
                schema: "erp",
                table: "MenuItems",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_Order",
                schema: "erp",
                table: "MenuItems",
                column: "OrderPosition");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_ParentId",
                schema: "erp",
                table: "MenuItems",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "UQ__OrderTyp__3E1CDC7C735BFDA7",
                schema: "erp",
                table: "OrderTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentMethod_Code",
                schema: "erp",
                table: "PaymentMethod",
                column: "MethodCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentScheduleStatus_Code",
                schema: "erp",
                table: "PaymentScheduleStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentStatus_Code",
                schema: "erp",
                table: "PaymentStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProdOrderLine_WorkCenterResourceId",
                schema: "erp",
                table: "ProdOrderLine",
                column: "WorkCenterResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjActivities_ProjId",
                schema: "erp",
                table: "ProjActivities",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAttachments_ProjId",
                schema: "erp",
                table: "ProjectAttachments",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Dates",
                schema: "erp",
                table: "ProjectDocumentRelation",
                columns: new[] { "PlannedDate", "ActualDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Document",
                schema: "erp",
                table: "ProjectDocumentRelation",
                columns: new[] { "DocumentType", "DocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Project",
                schema: "erp",
                table: "ProjectDocumentRelation",
                columns: new[] { "ProjectId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTagLink_ProjId",
                schema: "erp",
                table: "ProjectTagLink",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTagLink_TagId",
                schema: "erp",
                table: "ProjectTagLink",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "UQ__ProjectT__BDE0FD1DD1D75F59",
                schema: "erp",
                table: "ProjectTags",
                column: "TagName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_CurrencyCode",
                schema: "erp",
                table: "ProjTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_CustId",
                schema: "erp",
                table: "ProjTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ManagerId",
                schema: "erp",
                table: "ProjTable",
                column: "ManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ParentProjId",
                schema: "erp",
                table: "ProjTable",
                column: "ParentProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_PhaseId",
                schema: "erp",
                table: "ProjTable",
                column: "PhaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjGroupId",
                schema: "erp",
                table: "ProjTable",
                column: "ProjGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjId",
                schema: "erp",
                table: "ProjTable",
                column: "ProjId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjPriority",
                schema: "erp",
                table: "ProjTable",
                column: "ProjPriority");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjStatus",
                schema: "erp",
                table: "ProjTable",
                column: "ProjStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjType",
                schema: "erp",
                table: "ProjTable",
                column: "ProjType");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_RiskLevelId",
                schema: "erp",
                table: "ProjTable",
                column: "RiskLevelId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_VendId",
                schema: "erp",
                table: "ProjTable",
                column: "VendId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteOperation_WorkCenterId",
                schema: "erp",
                table: "RouteOperation",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_AgreementId",
                schema: "erp",
                table: "SalesAgreementLine",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_CreatedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementLine",
                column: "CreatedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_ItemId",
                schema: "erp",
                table: "SalesAgreementLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_ModifiedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementLine",
                column: "ModifiedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_UnitId",
                schema: "erp",
                table: "SalesAgreementLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_CreatedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementStatus",
                column: "CreatedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_IsActive",
                schema: "erp",
                table: "SalesAgreementStatus",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_ModifiedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementStatus",
                column: "ModifiedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_StatusCode",
                schema: "erp",
                table: "SalesAgreementStatus",
                column: "StatusCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_AgreementId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_AgreementStatus",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "AgreementStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CreatedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "CreatedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CurrencyCode",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CustId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_DeliveryTermsId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "DeliveryTermsId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ModifiedByNavigationRecId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "ModifiedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_PaymentTerms",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "PaymentTerms");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ProjectId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_SalesOrderId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_SalesQuotationId",
                schema: "erp",
                table: "SalesAgreementTable",
                column: "SalesQuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ValidDates",
                schema: "erp",
                table: "SalesAgreementTable",
                columns: new[] { "ValidFromDate", "ValidToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_CurrencyId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Invoice",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Item",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "ItemId",
                filter: "(\"ItemId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_LineTypeId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "LineTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Project",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "ProjectId",
                filter: "(\"ProjectId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_SalesOrderLineId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "SalesOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Status",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "LineStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_TaxGroupId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "TaxGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_UnitId",
                schema: "erp",
                table: "SalesInvoiceLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceLine_InvoiceLine",
                schema: "erp",
                table: "SalesInvoiceLine",
                columns: new[] { "InvoiceId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_CustId",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceDate",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "InvoiceDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceStatus",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "InvoiceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceType",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "InvoiceType");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_PaymentStatus",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "PaymentStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_Project",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_SalesOrderId",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_Status",
                schema: "erp",
                table: "SalesInvoiceTable",
                columns: new[] { "InvoiceStatus", "PaymentStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_TaxCompliance",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "TaxCompliance");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceTable_InvoiceId",
                schema: "erp",
                table: "SalesInvoiceTable",
                column: "InvoiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_SalesOrder_ExpectedShipDate",
                schema: "erp",
                table: "SalesOrder",
                column: "ExpectedShipDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CurrencyCode",
                schema: "erp",
                table: "SalesOrder",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CustId",
                schema: "erp",
                table: "SalesOrder",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_OrderTypeId",
                schema: "erp",
                table: "SalesOrder",
                column: "OrderTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_ProjId",
                schema: "erp",
                table: "SalesOrder",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_SalesOrderStatus",
                schema: "erp",
                table: "SalesOrder",
                column: "SalesOrderStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_SalesRepId",
                schema: "erp",
                table: "SalesOrder",
                column: "SalesRepId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_InventGroupId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "InventGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_ItemId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_QuotationLineId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "QuotationLineId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SalesCategoryId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "SalesCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SalesOrderId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_UnitId",
                schema: "erp",
                table: "SalesOrderLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLineStatus_CreatedByNavigationRecId",
                schema: "erp",
                table: "SalesOrderLineStatus",
                column: "CreatedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLineStatus_ModifiedByNavigationRecId",
                schema: "erp",
                table: "SalesOrderLineStatus",
                column: "ModifiedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "UC_SalesOrderLineStatus_StatusId",
                schema: "erp",
                table: "SalesOrderLineStatus",
                column: "StatusId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderStatus_StatusCode",
                schema: "erp",
                table: "SalesOrderStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderStatus_StatusId",
                schema: "erp",
                table: "SalesOrderStatus",
                column: "StatusId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_ItemId",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_QuotationId",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_UnitId",
                schema: "erp",
                table: "SalesQuotationLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CreatedBy",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CurrencyCode",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CustId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DeliveryTermsId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "DeliveryTermsId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_ModifiedBy",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_PaymentTerms",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "PaymentTerms");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_ProjectId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_SalesOrderId",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_SalesQuotationStatus",
                schema: "erp",
                table: "SalesQuotationTable",
                column: "SalesQuotationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodTable_CreatedByNavigationRecId",
                schema: "erp",
                table: "ShippingMethodTable",
                column: "CreatedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodTable_ModifiedByNavigationRecId",
                schema: "erp",
                table: "ShippingMethodTable",
                column: "ModifiedByNavigationRecId");

            migrationBuilder.CreateIndex(
                name: "UQ_TaxCompliance_Code",
                schema: "erp",
                table: "TaxCompliance",
                column: "ComplianceCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroup_Active",
                schema: "erp",
                table: "TaxGroup",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroup_Code",
                schema: "erp",
                table: "TaxGroup",
                column: "TaxGroupCode");

            migrationBuilder.CreateIndex(
                name: "UQ_TaxGroup_Code",
                schema: "erp",
                table: "TaxGroup",
                column: "TaxGroupCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroupDetail_TaxGroup",
                schema: "erp",
                table: "TaxGroupDetail",
                column: "TaxGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroupDetail_Validity",
                schema: "erp",
                table: "TaxGroupDetail",
                columns: new[] { "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_ProdOrderId",
                schema: "erp",
                table: "WorkCard",
                column: "ProdOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_ProdOrderLineId",
                schema: "erp",
                table: "WorkCard",
                column: "ProdOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_WorkCenterId",
                schema: "erp",
                table: "WorkCard",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardDowntime_WorkCardId",
                schema: "erp",
                table: "WorkCardDowntime",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardMaterialUsage_WorkCardId",
                schema: "erp",
                table: "WorkCardMaterialUsage",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardOperation_WorkCardId",
                schema: "erp",
                table: "WorkCardOperation",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardQualityCheck_WorkCardId",
                schema: "erp",
                table: "WorkCardQualityCheck",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardStatusHistory_WorkCardId",
                schema: "erp",
                table: "WorkCardStatusHistory",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "UQ__WorkCent__A25C5AA76DBBABF4",
                schema: "erp",
                table: "WorkCenter",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterCalendar_WorkCenterId",
                schema: "erp",
                table: "WorkCenterCalendar",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterCapability_WorkCenterId",
                schema: "erp",
                table: "WorkCenterCapability",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterResource_WorkCenterId",
                schema: "erp",
                table: "WorkCenterResource",
                column: "WorkCenterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "BillOfMaterials",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "BOMLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CompanyConfiguration",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CompanyInfo",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ContractTypeDictionary",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CountryTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmActivityTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmOpportunityTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "EmployeeContracts",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "EmployeeSkills",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventBatchTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventDimTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventLocationTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventPalletTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventSerialTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventSiteTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoiceAttachments",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoicePaymentSchedule",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Logs",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "MenuItems",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "NumberSequence",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PriorityLevel",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProdIssue",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProdIssueLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProdOrderComponent",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjActivities",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectAttachments",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectDocumentRelation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectTagLink",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PurchOrder",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PurchOrderLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Route",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "RouteOperation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesAgreementLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesGroup",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesInvoiceLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrderLineStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ShippingMethodTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "TaxGroupDetail",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "wmsInventLocationTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCardDowntime",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCardMaterialUsage",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCardOperation",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCardQualityCheck",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCardStatusHistory",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCenterCalendar",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCenterCapability",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmActivityTypeTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmContactPerson",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmLeadTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStageTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStatusTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Skills",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "AttachmentCategory",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "AttachmentFileType",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PaymentMethod",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PaymentScheduleStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "DocumentType",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectTags",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCenterGroup",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesAgreementTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoiceLineType",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoiceLineStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesInvoiceTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrderLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "TaxGroup",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCard",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmDepartmentTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmPositionTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CrmLeadStatusTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesAgreementStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoiceStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InvoiceType",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PaymentStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "TaxCompliance",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventGroupTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesCategory",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesQuotationLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProdOrder",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProdOrderLine",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesQuotationTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "UnitTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCenterResource",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "InventTypeTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "DeliveryTerms",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "PaymentTermsTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrder",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesQuotationStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "WorkCenter",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "OrderTypeTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "SalesOrderStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CurrencyTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CustTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Employees",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjGroup",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjType",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectPhase",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectPrioryty",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "ProjectStatus",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "RiskLevel",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "VendTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "CustomerTypeTable",
                schema: "erp");

            migrationBuilder.DropTable(
                name: "Locations",
                schema: "erp");

            migrationBuilder.DropSequence(
                name: "AttachmentSequence",
                schema: "erp");
        }
    }
}
