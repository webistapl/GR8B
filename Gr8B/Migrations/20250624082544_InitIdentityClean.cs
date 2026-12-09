using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gr8B.Migrations
{
    /// <inheritdoc />
    public partial class InitIdentityClean : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "AttachmentSequence",
                minValue: 1L,
                maxValue: 999999L,
                cyclic: true);

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttachmentCategory",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryCode = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentCategory", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "AttachmentFileType",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MimeType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    FileExtension = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    IsImage = table.Column<bool>(type: "bit", nullable: false),
                    MaxAllowedSizeKB = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentFileType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntityId = table.Column<long>(type: "bigint", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangeDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ChangedBy = table.Column<long>(type: "bigint", nullable: false),
                    ChangedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ChangeDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "BillOfMaterials",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__BillOfMa__360414DFEDF8F0C8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "BOMLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BOMId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    Position = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__BOMLine__360414DF69887798", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyConfiguration",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ViewRecordNum = table.Column<int>(type: "int", nullable: false),
                    tempDir = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ReportFontName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ReportFontSize = table.Column<int>(type: "int", nullable: true),
                    AdminEmail = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ReportListFontName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ReportListFontSize = table.Column<int>(type: "int", nullable: true),
                    SelectedRecordColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyConfiguration", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyInfo",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyAddressStreet = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CompanyAddressCity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CompanyAddressZIP = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CompanyPhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CompanyEmail = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CompanyWebPage = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    REGON = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CompanyBankAccount = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyInfo", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ContractTypeDictionary",
                columns: table => new
                {
                    ContractTypeId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Contract__68A61565CD7FCE4A", x => x.ContractTypeId);
                });

            migrationBuilder.CreateTable(
                name: "CountryTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CountryAlias = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountryTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmActivityTypeTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmActiv__360414DF83503487", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmDepartmentTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmDepar__360414DF9F917AF8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmLeadStatusTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmLeadS__360414DF83715132", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStageTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF557E756D", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityStatusTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF04FBE795", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CrmPositionTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmPosit__360414DF7224CFDA", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CurrencyTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurrencyCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CurrencyName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurrencyTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CustInvoiceLine_DEL",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LineNum = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    InventGroup = table.Column<long>(type: "bigint", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<float>(type: "real", nullable: false),
                    Price = table.Column<decimal>(type: "money", nullable: false),
                    DiscountAmount = table.Column<float>(type: "real", nullable: false),
                    DiscountPercent = table.Column<float>(type: "real", nullable: false),
                    Tax = table.Column<long>(type: "bigint", nullable: false),
                    TaxAmount = table.Column<float>(type: "real", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    CustInvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    SalesCategoryId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustInvoiceLine", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CustInvoiceTable_DEL",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustInvoiceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    CompanyStreet = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyCity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyCountry = table.Column<long>(type: "bigint", nullable: false),
                    CompanyZIP = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CompanyNIP = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CustStreet = table.Column<string>(type: "nchar(10)", fixedLength: true, maxLength: 10, nullable: false),
                    CustCity = table.Column<string>(type: "nchar(10)", fixedLength: true, maxLength: 10, nullable: false),
                    CustCountry = table.Column<long>(type: "bigint", nullable: false),
                    CustZIP = table.Column<string>(type: "nchar(10)", fixedLength: true, maxLength: 10, nullable: false),
                    CustNIP = table.Column<string>(type: "nchar(10)", fixedLength: true, maxLength: 10, nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SaleDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Worker = table.Column<long>(type: "bigint", nullable: false),
                    CompanyBankAccount = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustInvoiceStatus = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustInvoiceTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "CustomerTypeTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Customer__360414DFE7776BF8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryTerms",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryTermCode = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IncotermsVersion = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    IsFreightPaidBySeller = table.Column<bool>(type: "bit", nullable: true),
                    IsInsuranceIncluded = table.Column<bool>(type: "bit", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: true, defaultValue: true),
                    DefaultShippingMethod = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Delivery__360414DF46601054", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Departments_DEL",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DepartmentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ParentDepartmentId = table.Column<long>(type: "bigint", nullable: true),
                    ManagerId = table.Column<long>(type: "bigint", nullable: true),
                    CostCenter = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_Departments_Parent",
                        column: x => x.ParentDepartmentId,
                        principalTable: "Departments_DEL",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "DocumentType",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Module = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    WorkflowType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    FinancialImpact = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: true, defaultValue: true),
                    IconName = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    ColorCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentType", x => x.RecId);
                    table.UniqueConstraint("AK_DocumentType_TypeCode", x => x.TypeCode);
                });

            migrationBuilder.CreateTable(
                name: "InventBatchTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BatchName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventBatchTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventDimTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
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
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventGroupAlias = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    InventGroupName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventGroupTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventLocationTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LocationId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LocationName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SiteId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventLocationTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventPalletTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PalletId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PalletName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventPalletTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventSerialTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SerialId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SerialName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventSerialTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventSiteTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SiteId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SiteName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventSiteTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InventTypeTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__InventTy__360414DF756882CE", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLineStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLineStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLineType",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsTaxable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDiscountAllowed = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    AccountingCategory = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLineType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsFinal = table.Column<bool>(type: "bit", nullable: false),
                    WorkflowOrder = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceType",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Locations",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LocationCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LocationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Locations", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Logs",
                columns: table => new
                {
                    LogId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Level = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    CallSite = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    Type = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    Message = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    StackTrace = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    InnerException = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    AdditionalInfo = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    LoggedOnDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getutcdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_logs", x => x.LogId);
                });

            migrationBuilder.CreateTable(
                name: "MenuItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    OrderPosition = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RequiredRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MenuGroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsHeader = table.Column<bool>(type: "bit", nullable: false),
                    CollapseTarget = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IconColor = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "text-white")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItems_MenuItems",
                        column: x => x.ParentId,
                        principalTable: "MenuItems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NumberSequnces",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NumsCount = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Pre = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Suff = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Numbers", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "OrderTypeTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__OrderTyp__360414DF95D97C94", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentMethod",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MethodCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    MethodName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    PaymentTerm = table.Column<int>(type: "int", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMethod", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentScheduleStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentScheduleStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PaymentStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Positions_DEL",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PositionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Positions", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PriorityLevel",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Priority__360414DF99C68520", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdIssue",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProdOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IssueDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    IssuedBy = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdIssu__360414DF313A3493", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdIssueLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IssueId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    WarehouseId = table.Column<int>(type: "int", nullable: true),
                    LocationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdIssu__360414DFF3CC43F7", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdOrder",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProdOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    CreatedUser = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    CompletionPercent = table.Column<double>(type: "float", nullable: true, defaultValue: 0.0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdOrde__33C3ADBF63BBE0BF", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProdOrderComponent",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProdOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyRequired = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    QtyIssued = table.Column<decimal>(type: "decimal(18,3)", nullable: true, defaultValue: 0m),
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
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectP__360414DFE2AAF2EF", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectPrioryty",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectP__360414DF5518837A", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectS__360414DFD7DB7EC8", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTags",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TagName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectT__360414DFA880D97E", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjGroup",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GroupId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    GroupName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GroupType = table.Column<long>(type: "bigint", nullable: true),
                    WorkerResponsible = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BudgetAmount = table.Column<decimal>(type: "decimal(32,16)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: true, defaultValue: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjGroup", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "ProjType",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjType", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrder",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VendId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    ConfirmedDeliveryDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    DeliveryDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    PurchOrderStatus = table.Column<int>(type: "int", nullable: false),
                    Memo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrder", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "PurchOrderLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchOrderId = table.Column<long>(type: "bigint", nullable: false),
                    RefSalesOrderLine = table.Column<long>(type: "bigint", nullable: true),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    QtyOrdered = table.Column<float>(type: "real", nullable: true),
                    DeliveryDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    ConfirmDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    Price = table.Column<decimal>(type: "money", nullable: true),
                    Unit = table.Column<long>(type: "bigint", nullable: true),
                    QtyRecieved = table.Column<float>(type: "real", nullable: true),
                    PurchOrderLineStatus = table.Column<int>(type: "int", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "money", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "money", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchOrderLine", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "RiskLevel",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RiskLeve__360414DFEF137CE9", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Route",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Route__360414DFFD91694D", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesCategory",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesCategoryId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SalesCategoryName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDisabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesCategory", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesGroup",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false),
                    SalesGroupId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SalesGroupName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDisabled = table.Column<bool>(type: "bit", nullable: false),
                    SalesGroupDescription = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationStatus", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "Skills",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SkillCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SkillName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Skills", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "SystemUserX",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Ailas = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemUser", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "TaxCompliance",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComplianceCode = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    ComplianceName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TaxRate = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IsReverseCharge = table.Column<bool>(type: "bit", nullable: false),
                    IsEU = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxCompliance", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "TaxGroup",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaxGroupCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    TaxGroupName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TaxRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TaxType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsReverseCharge = table.Column<bool>(type: "bit", nullable: false),
                    IsEU = table.Column<bool>(type: "bit", nullable: false),
                    GLAccount = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxGroup", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "UnitTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UnitId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UnitName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "VendTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendAlias = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VendName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NIP = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ZIP = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Street = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Country = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VendTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "wmsInventLocationTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    wmsLocationId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    wmsLocationName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wmsInventLocationTable", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenter",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WorkCenterGroupId = table.Column<int>(type: "int", nullable: true),
                    CalendarId = table.Column<long>(type: "bigint", nullable: true),
                    CapacityPerHour = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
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
                columns: table => new
                {
                    RecId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CostCategoryId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF9D352EC7", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustAlias = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CustName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NIP = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ZIP = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Street = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Country = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CustomerTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CustTable_CustomerType",
                        column: x => x.CustomerTypeId,
                        principalTable: "CustomerTypeTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InventTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Length = table.Column<double>(type: "float", nullable: true),
                    Width = table.Column<double>(type: "float", nullable: true),
                    Height = table.Column<double>(type: "float", nullable: true),
                    Weight = table.Column<double>(type: "float", nullable: true),
                    PackQty = table.Column<double>(type: "float", nullable: true),
                    PalletQty = table.Column<double>(type: "float", nullable: true),
                    Price = table.Column<decimal>(type: "money", nullable: true),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    EAN = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ItemName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    VendorId = table.Column<long>(type: "bigint", nullable: false),
                    InventGroupId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    CurrencyId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 11L),
                    InventTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTable", x => x.RecId)
                        .Annotation("SqlServer:Clustered", false);
                    table.ForeignKey(
                        name: "FK_InventTable_InventType",
                        column: x => x.InventTypeId,
                        principalTable: "InventTypeTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(102)", maxLength: 102, nullable: true, computedColumnSql: "((ltrim(rtrim([LastName]))+', ')+ltrim(rtrim([FirstName])))", stored: false),
                    Gender = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    HireDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TerminationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PositionId = table.Column<long>(type: "bigint", nullable: true),
                    DepartmentId = table.Column<long>(type: "bigint", nullable: true),
                    ManagerId = table.Column<long>(type: "bigint", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Mobile = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_Employees_Departments",
                        column: x => x.DepartmentId,
                        principalTable: "Departments_DEL",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_Employees_Locations",
                        column: x => x.LocationId,
                        principalTable: "Locations",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_Employees_Positions",
                        column: x => x.PositionId,
                        principalTable: "Positions_DEL",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "TaxGroupDetail",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaxGroupId = table.Column<long>(type: "bigint", nullable: false),
                    TaxRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    CountryCode = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: true),
                    RegionCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    ItemCategory = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxGroupDetail", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_TaxGroupDetail_TaxGroup",
                        column: x => x.TaxGroupId,
                        principalTable: "TaxGroup",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterCalendar",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsWorkingDay = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF182CE222", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterCalendar_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterCapability",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    OperationTypeId = table.Column<int>(type: "int", nullable: false),
                    EfficiencyFactor = table.Column<decimal>(type: "decimal(5,2)", nullable: true, defaultValueSql: "((1.00))"),
                    SetupTime = table.Column<decimal>(type: "decimal(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414DF222E58E8", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterCapability_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCenterResource",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    ResourceType = table.Column<int>(type: "int", nullable: false),
                    ResourceCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Capacity = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCent__360414FF6F40A875", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCenterResource_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "RouteOperation",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteId = table.Column<long>(type: "bigint", nullable: false),
                    OperationNum = table.Column<int>(type: "int", nullable: false),
                    WorkCenterId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StandardHours = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    SetupHours = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    WorkCenterGroupId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RouteOpe__360414DF36386A03", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_RouteOperation_WorkCenterGroup",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenterGroup",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmContactPerson",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustAccount = table.Column<long>(type: "bigint", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(201)", maxLength: 201, nullable: false, computedColumnSql: "(([FirstName]+' ')+[LastName])", stored: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Position = table.Column<long>(type: "bigint", nullable: true),
                    Department = table.Column<long>(type: "bigint", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsMainContact = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmConta__360414DF60657B69", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_CustTable",
                        column: x => x.CustAccount,
                        principalTable: "CustTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_Department",
                        column: x => x.Department,
                        principalTable: "CrmDepartmentTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CrmContactPerson_Position",
                        column: x => x.Position,
                        principalTable: "CrmPositionTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CrmLeadTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContactPerson = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: false),
                    ConvertedToCustId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmLeadT__360414DF2566486B", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__CrmLeadTa__Conve__174363E2",
                        column: x => x.ConvertedToCustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmLeadTa__Statu__164F3FA9",
                        column: x => x.StatusId,
                        principalTable: "CrmLeadStatusTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesContacts_DEL",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Position = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Contacts__80973A22D1AD05F5", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__Contacts__CustId__662B2B3B",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOpportunities",
                columns: table => new
                {
                    RecId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    Stage = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Probability = table.Column<int>(type: "int", nullable: true),
                    CloseDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OwnerUserID = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Opportun__360414DF15B044C7", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__Opportuni__CustI__69FBBC1F",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__Opportuni__Owner__6CD828CA",
                        column: x => x.OwnerUserID,
                        principalTable: "SystemUserX",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "EmployeeContracts",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ContractType = table.Column<int>(type: "int", nullable: false),
                    ContractNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Salary = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    WorkingHours = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeContracts", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_EmployeeContracts_Employees",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "EmployeeSkills",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    SkillId = table.Column<long>(type: "bigint", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: true),
                    CertificationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpirationDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeSkills", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_EmployeeSkills_Employees",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_EmployeeSkills_Skills",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "NumberSequence",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CompanyId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Format = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NextNumber = table.Column<int>(type: "int", nullable: false),
                    LastReset = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ResetAnnually = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__NumberSe__360414DF53227BF2", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_NumberSequence_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_NumberSequence_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "PaymentTermsTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PaymentT__360414DF166FE4BC", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_PaymentTermsTable_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_PaymentTermsTable_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProjName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ProjStatus = table.Column<long>(type: "bigint", nullable: true),
                    ProjType = table.Column<long>(type: "bigint", nullable: true),
                    ProjGroupId = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    ManagerId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator menedżera projektu - powiązany z tabelą Employees"),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ProjPriority = table.Column<long>(type: "bigint", nullable: true, defaultValue: 0L),
                    BudgetAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    ActualAmount = table.Column<decimal>(type: "decimal(19,4)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CustId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator klienta - powiązany z tabelą CustTable"),
                    VendId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator dostawcy/wykonawcy - powiązany z tabelą VendTable"),
                    PhaseId = table.Column<long>(type: "bigint", nullable: true),
                    RiskLevelId = table.Column<long>(type: "bigint", nullable: true, comment: "Identyfikator poziomu ryzyka projektu - powiązany z tabelą RiskLevel"),
                    ProgressPercent = table.Column<int>(type: "int", nullable: true),
                    ParentProjId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProjTable_Currency",
                        column: x => x.CurrencyCode,
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_CustTable",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_Employees_Manager",
                        column: x => x.ManagerId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ParentProj",
                        column: x => x.ParentProjId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjGroup",
                        column: x => x.ProjGroupId,
                        principalTable: "ProjGroup",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjType",
                        column: x => x.ProjType,
                        principalTable: "ProjType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectPhase",
                        column: x => x.PhaseId,
                        principalTable: "ProjectPhase",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectPriority",
                        column: x => x.ProjPriority,
                        principalTable: "ProjectPrioryty",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_ProjectStatus",
                        column: x => x.ProjStatus,
                        principalTable: "ProjectStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_RiskLevel",
                        column: x => x.RiskLevelId,
                        principalTable: "RiskLevel",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ProjTable_VendTable",
                        column: x => x.VendId,
                        principalTable: "VendTable",
                        principalColumn: "RecId");
                },
                comment: "Tabela główna projektów - zawiera wszystkie podstawowe informacje o projektach");

            migrationBuilder.CreateTable(
                name: "SalesAgreementStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementStatus", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementStatus_Employees_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementStatus_Employees_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderLineStatus",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StatusId = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    AllowCancel = table.Column<bool>(type: "bit", nullable: false),
                    AllowEdit = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLineStatus", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrderLineStatus_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLineStatus_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ShippingMethodTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Shipping__360414DFF21CD04D", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ShippingMethodTable_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_ShippingMethodTable_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProdOrderLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProdOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OperationNum = table.Column<int>(type: "int", nullable: false),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PlannedHours = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    ActualHours = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CompletedQty = table.Column<decimal>(type: "decimal(18,3)", nullable: true, defaultValue: 0m),
                    WorkCenterResourceId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProdOrde__360414DFDA683EC7", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProdOrderLine_WorkCenterResource",
                        column: x => x.WorkCenterResourceId,
                        principalTable: "WorkCenterResource",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmActivityTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActivityDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OwnerId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmActiv__360414DFDE62AD2B", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmActivity_ContactPerson",
                        column: x => x.ContactPersonRecId,
                        principalTable: "CrmContactPerson",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__CrmActivi__Activ__0CC5D56F",
                        column: x => x.ActivityTypeId,
                        principalTable: "CrmActivityTypeTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmActivi__CustI__0BD1B136",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmActivi__Owner__0DB9F9A8",
                        column: x => x.OwnerId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "CrmOpportunityTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CustId = table.Column<long>(type: "bigint", nullable: true),
                    LeadId = table.Column<long>(type: "bigint", nullable: true),
                    EstRevenue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CloseDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StageId = table.Column<long>(type: "bigint", nullable: true),
                    StatusId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysutcdatetime())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonRecId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CrmOppor__360414DF9A0B288E", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_CrmOpportunity_ContactPerson",
                        column: x => x.ContactPersonRecId,
                        principalTable: "CrmContactPerson",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__CrmOpport__CustI__249D5F00",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__LeadI__25918339",
                        column: x => x.LeadId,
                        principalTable: "CrmLeadTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Respo__286DEFE4",
                        column: x => x.ResponsibleId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Stage__2685A772",
                        column: x => x.StageId,
                        principalTable: "CrmOpportunityStageTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__CrmOpport__Statu__2779CBAB",
                        column: x => x.StatusId,
                        principalTable: "CrmOpportunityStatusTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesInteractions",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    ContactId = table.Column<long>(type: "bigint", nullable: true),
                    InteractionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InteractionDate = table.Column<DateTime>(type: "datetime", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "COMPLETED"),
                    OwnerUserId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__SalesInt__360414DFEDF55327", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__SalesInte__Conta__1C873BEC",
                        column: x => x.ContactId,
                        principalTable: "SalesContacts_DEL",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK__SalesInte__CustI__1A9EF37A",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__SalesInte__Owner__1B9317B3",
                        column: x => x.OwnerUserId,
                        principalTable: "SystemUserX",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjActivities",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivityId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    Status = table.Column<long>(type: "bigint", nullable: false),
                    Priority = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjActivities", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_ProjActivities_ProjTable",
                        column: x => x.ProjId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectAttachments",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UploadedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectA__360414DF14A81328", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__ProjectAt__ProjI__1D114BD1",
                        column: x => x.ProjId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectDocumentRelation",
                columns: table => new
                {
                    RelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    DocumentId = table.Column<long>(type: "bigint", nullable: false),
                    RelationRole = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    FinancialWeight = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IsCriticalPath = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    PlannedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ActualDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true, defaultValue: "ACTIVE"),
                    CustomAttributes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(sysdatetime())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDocumentRelation", x => x.RelationId);
                    table.ForeignKey(
                        name: "FK_ProjectDocumentRelation_DocumentType",
                        column: x => x.DocumentType,
                        principalTable: "DocumentType",
                        principalColumn: "TypeCode");
                    table.ForeignKey(
                        name: "FK_ProjectDocumentRelation_Project",
                        column: x => x.ProjectId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "ProjectTagLink",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjId = table.Column<long>(type: "bigint", nullable: false),
                    TagId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ProjectT__360414DF2C7446A1", x => x.RecId);
                    table.ForeignKey(
                        name: "FK__ProjectTa__ProjI__1758727B",
                        column: x => x.ProjId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK__ProjectTa__TagId__184C96B4",
                        column: x => x.TagId,
                        principalTable: "ProjectTags",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrder",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false, comment: "Autonumer")
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, comment: "Identyfikator"),
                    Description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true, comment: "Opis do zamówienia"),
                    CustId = table.Column<long>(type: "bigint", nullable: true, comment: "Id odbiorcy z optimy"),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())", comment: "Data utworzenia"),
                    CreatedUser = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderStatus = table.Column<long>(type: "bigint", nullable: false),
                    ExtSalesOrderId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ProjId = table.Column<long>(type: "bigint", nullable: true),
                    ExpectedShipDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    PaymentTermsId = table.Column<long>(type: "bigint", nullable: true),
                    ShippingMethodId = table.Column<long>(type: "bigint", nullable: true),
                    TotalAmount = table.Column<decimal>(type: "money", nullable: true, defaultValue: 0m),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: true),
                    SalesRepId = table.Column<long>(type: "bigint", nullable: false),
                    OrderTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrder", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrder_CreatedUser",
                        column: x => x.CreatedUser,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_Currency",
                        column: x => x.CurrencyCode,
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_Customer",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_OrderType",
                        column: x => x.OrderTypeId,
                        principalTable: "OrderTypeTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_ProjTable",
                        column: x => x.ProjId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_SalesRep",
                        column: x => x.SalesRepId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrder_Status",
                        column: x => x.SalesOrderStatus,
                        principalTable: "SalesOrderStatus",
                        principalColumn: "RecId");
                },
                comment: "Zamówienia produktów");

            migrationBuilder.CreateTable(
                name: "WorkCard",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ProdOrderId = table.Column<long>(type: "bigint", nullable: true),
                    ProdOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    WorkCenterId = table.Column<long>(type: "bigint", nullable: false),
                    WorkCenterResourceId = table.Column<long>(type: "bigint", nullable: true),
                    WorkerId = table.Column<long>(type: "bigint", nullable: false),
                    PlannedStart = table.Column<DateTime>(type: "datetime", nullable: true),
                    PlannedEnd = table.Column<DateTime>(type: "datetime", nullable: true),
                    ActualStart = table.Column<DateTime>(type: "datetime", nullable: true),
                    ActualEnd = table.Column<DateTime>(type: "datetime", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Priority = table.Column<int>(type: "int", nullable: true),
                    QtyPlanned = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    QtyCompleted = table.Column<decimal>(type: "decimal(18,3)", nullable: true, defaultValue: 0m),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    LastUpdated = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__B00EF5F5DDB07368", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCard_ProdOrder",
                        column: x => x.ProdOrderId,
                        principalTable: "ProdOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_WorkCard_ProdOrderLine",
                        column: x => x.ProdOrderLineId,
                        principalTable: "ProdOrderLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_WorkCard_WorkCenter",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenter",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesInvoiceTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    InvoiceType = table.Column<long>(type: "bigint", nullable: true),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    SalesQuotationId = table.Column<long>(type: "bigint", nullable: true),
                    SalesAgreementId = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryNoteId = table.Column<long>(type: "bigint", nullable: true),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    ShipToId = table.Column<long>(type: "bigint", nullable: true),
                    ContactPersonId = table.Column<long>(type: "bigint", nullable: true),
                    NetAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    OutstandingAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    DiscountTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    InvoiceStatus = table.Column<long>(type: "bigint", nullable: true),
                    PaymentStatus = table.Column<long>(type: "bigint", nullable: true),
                    ApprovalStatus = table.Column<long>(type: "bigint", nullable: true),
                    IsPosted = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    IsExported = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    CostCenterId = table.Column<long>(type: "bigint", nullable: true),
                    IsElectronic = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    EInvoiceGuid = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FiscalizationId = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    TaxCompliance = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    PostedBy = table.Column<long>(type: "bigint", nullable: true),
                    PostedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InternalComments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AttachmentsCount = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesInvoiceTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_CustTable",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_InvoiceStatus",
                        column: x => x.InvoiceStatus,
                        principalTable: "InvoiceStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_InvoiceType",
                        column: x => x.InvoiceType,
                        principalTable: "InvoiceType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_PaymentStatus",
                        column: x => x.PaymentStatus,
                        principalTable: "PaymentStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_ProjTable",
                        column: x => x.ProjectId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceTable_TaxCompliance",
                        column: x => x.TaxCompliance,
                        principalTable: "TaxCompliance",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    QuotationDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    SalesQuotationStatus = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "('0')"),
                    ValidUntilDate = table.Column<DateTime>(type: "datetime", nullable: false),
                    PaymentTerms = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryTermsId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_CurrencyTable",
                        column: x => x.CurrencyCode,
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_CustTable",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_DeliveryTerms",
                        column: x => x.DeliveryTermsId,
                        principalTable: "DeliveryTerms",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_Employees_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_Employees_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_PaymentTermsTable",
                        column: x => x.PaymentTerms,
                        principalTable: "PaymentTermsTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_ProjTable",
                        column: x => x.ProjectId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationTable_SalesQuotationStatus",
                        column: x => x.SalesQuotationStatus,
                        principalTable: "SalesQuotationStatus",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardDowntime",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    ReasonCode = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsPlanned = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__1887C0146C4F1789", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardDowntime_WorkCard",
                        column: x => x.WorkCardId,
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardMaterialUsage",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyUsed = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    BatchNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    WarehouseId = table.Column<long>(type: "bigint", nullable: true),
                    Confirmed = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF90875746", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardMaterialUsage_WorkCard",
                        column: x => x.WorkCardId,
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardOperation",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    OperationType = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StandardTime = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    ActualTime = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    ResultCode = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedBy = table.Column<long>(type: "bigint", nullable: true),
                    CompletionDate = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF78266E14", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardOperation_WorkCard",
                        column: x => x.WorkCardId,
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardQualityCheck",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    CheckType = table.Column<int>(type: "int", nullable: false),
                    CheckResult = table.Column<int>(type: "int", nullable: true),
                    InspectorId = table.Column<long>(type: "bigint", nullable: true),
                    CheckDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DocumentReference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF00904AEB", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardQualityCheck_WorkCard",
                        column: x => x.WorkCardId,
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "WorkCardStatusHistory",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCardId = table.Column<long>(type: "bigint", nullable: false),
                    OldStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    ChangeDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ChangedBy = table.Column<long>(type: "bigint", nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__WorkCard__360414DF0650E3B8", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_WorkCardStatusHistory_WorkCard",
                        column: x => x.WorkCardId,
                        principalTable: "WorkCard",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InvoiceAttachments",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    AttachmentNumber = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FileTypeId = table.Column<long>(type: "bigint", nullable: false),
                    FileSizeKB = table.Column<int>(type: "int", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StorageSystem = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    CategoryId = table.Column<long>(type: "bigint", nullable: true),
                    IsSigned = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    SignatureDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    SignatureUserId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: true, defaultValue: 1),
                    IsCurrentVersion = table.Column<bool>(type: "bit", nullable: true, defaultValue: true),
                    UploadedBy = table.Column<long>(type: "bigint", nullable: false),
                    UploadedOn = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime", nullable: true),
                    Checksum = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceAttachments", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_Category",
                        column: x => x.CategoryId,
                        principalTable: "AttachmentCategory",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_FileType",
                        column: x => x.FileTypeId,
                        principalTable: "AttachmentFileType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_SalesInvoice",
                        column: x => x.InvoiceId,
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_SignatureUser",
                        column: x => x.SignatureUserId,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoiceAttachments_UploadedBy",
                        column: x => x.UploadedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "InvoicePaymentSchedule",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    ScheduleNumber = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StatusId = table.Column<long>(type: "bigint", nullable: false),
                    PaidDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PaymentMethodId = table.Column<long>(type: "bigint", nullable: true),
                    ActualAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BankTransactionRef = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoicePaymentSchedule", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_PaymentMethod",
                        column: x => x.PaymentMethodId,
                        principalTable: "PaymentMethod",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_PaymentScheduleStatus",
                        column: x => x.StatusId,
                        principalTable: "PaymentScheduleStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_InvoicePaymentSchedule_SalesInvoice",
                        column: x => x.InvoiceId,
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SalesAgreementTable",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgreementId = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AgreementDate = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    CustId = table.Column<long>(type: "bigint", nullable: false),
                    AgreementStatus = table.Column<long>(type: "bigint", nullable: false),
                    ValidFromDate = table.Column<DateTime>(type: "datetime", nullable: false),
                    ValidToDate = table.Column<DateTime>(type: "datetime", nullable: false),
                    PaymentTerms = table.Column<long>(type: "bigint", nullable: true),
                    DeliveryTermsId = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<long>(type: "bigint", nullable: false),
                    SalesQuotationId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementTable", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_AgreementStatus",
                        column: x => x.AgreementStatus,
                        principalTable: "SalesAgreementStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_CurrencyTable",
                        column: x => x.CurrencyCode,
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_CustTable",
                        column: x => x.CustId,
                        principalTable: "CustTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_DeliveryTerms",
                        column: x => x.DeliveryTermsId,
                        principalTable: "DeliveryTerms",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_Employees_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_Employees_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_PaymentTermsTable",
                        column: x => x.PaymentTerms,
                        principalTable: "PaymentTermsTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_ProjTable",
                        column: x => x.ProjectId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementTable_SalesQuotation",
                        column: x => x.SalesQuotationId,
                        principalTable: "SalesQuotationTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesQuotationLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationId = table.Column<long>(type: "bigint", nullable: false),
                    LineNum = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SalesQty = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    SalesPrice = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    LineDiscountAmount = table.Column<decimal>(type: "decimal(5,2)", nullable: true, defaultValue: 0m),
                    LineDiscountPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true, defaultValue: 0m),
                    LineAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    RequestedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesQuotationLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_Employees_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_Employees_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_InventTable",
                        column: x => x.ItemId,
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_SalesQuotation",
                        column: x => x.QuotationId,
                        principalTable: "SalesQuotationTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesQuotationLine_UnitTable",
                        column: x => x.UnitId,
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesAgreementLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgreementId = table.Column<long>(type: "bigint", nullable: false),
                    LineNum = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: true, defaultValue: 0m),
                    LineAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    TaxGroup = table.Column<long>(type: "bigint", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    MinOrderQty = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    MaxOrderQty = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    DeliveryLeadTime = table.Column<int>(type: "int", nullable: true),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesAgreementLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_Employees_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_Employees_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_InventTable",
                        column: x => x.ItemId,
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_SalesAgreement",
                        column: x => x.AgreementId,
                        principalTable: "SalesAgreementTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesAgreementLine_UnitTable",
                        column: x => x.UnitId,
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesOrderId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    QtyOrdered = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    CompletionDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    OrderedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    UnitId = table.Column<long>(type: "bigint", nullable: true),
                    CompletionPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    CustItemId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    SalesLineStatus = table.Column<int>(type: "int", nullable: true),
                    PurchOrderStatus = table.Column<int>(type: "int", nullable: true),
                    ProdTransStatus = table.Column<int>(type: "int", nullable: true),
                    InventGroupId = table.Column<long>(type: "bigint", nullable: true),
                    SalesCategoryId = table.Column<long>(type: "bigint", nullable: true),
                    DiscountAmount = table.Column<decimal>(type: "money", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "money", nullable: false),
                    TotalLineAmount = table.Column<decimal>(type: "money", nullable: true, defaultValue: 0m),
                    SalesPrice = table.Column<decimal>(type: "money", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    TaxRate = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    TaxAmount = table.Column<decimal>(type: "money", nullable: true),
                    WarehouseId = table.Column<long>(type: "bigint", nullable: true),
                    BatchNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    ClosedBy = table.Column<long>(type: "bigint", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    QuotationLineId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_InventGroup",
                        column: x => x.InventGroupId,
                        principalTable: "InventGroupTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_InventTable",
                        column: x => x.ItemId,
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesCategory",
                        column: x => x.SalesCategoryId,
                        principalTable: "SalesCategory",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesOrder",
                        column: x => x.SalesOrderId,
                        principalTable: "SalesOrder",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_SalesQuotationLine",
                        column: x => x.QuotationLineId,
                        principalTable: "SalesQuotationLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_Unit",
                        column: x => x.UnitId,
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_User_ClosedBy",
                        column: x => x.ClosedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesOrderLine_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalTable: "Employees",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateTable(
                name: "SalesInvoiceLine",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    LineTypeId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DetailedDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    UnitId = table.Column<long>(type: "bigint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    CurrencyId = table.Column<long>(type: "bigint", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", nullable: true, defaultValue: 1m),
                    DiscountPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: true, defaultValue: 0m),
                    NetAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    TaxGroupId = table.Column<long>(type: "bigint", nullable: true),
                    LineStatusId = table.Column<long>(type: "bigint", nullable: false),
                    DeliveryNoteId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderLineId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    CostCenterId = table.Column<long>(type: "bigint", nullable: true),
                    GLAccount = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    IsManualEntry = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesInvoiceLine", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Currency",
                        column: x => x.CurrencyId,
                        principalTable: "CurrencyTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_InventTable",
                        column: x => x.ItemId,
                        principalTable: "InventTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_InvoiceLineType",
                        column: x => x.LineTypeId,
                        principalTable: "InvoiceLineType",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_LineStatus",
                        column: x => x.LineStatusId,
                        principalTable: "InvoiceLineStatus",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Project",
                        column: x => x.ProjectId,
                        principalTable: "ProjTable",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_SalesInvoice",
                        column: x => x.InvoiceId,
                        principalTable: "SalesInvoiceTable",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_SalesOrderLine",
                        column: x => x.SalesOrderLineId,
                        principalTable: "SalesOrderLine",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_TaxGroup",
                        column: x => x.TaxGroupId,
                        principalTable: "TaxGroup",
                        principalColumn: "RecId");
                    table.ForeignKey(
                        name: "FK_SalesInvoiceLine_Unit",
                        column: x => x.UnitId,
                        principalTable: "UnitTable",
                        principalColumn: "RecId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_EmployeeId",
                table: "AspNetUsers",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_AttachmentCategory_Code",
                table: "AttachmentCategory",
                column: "CategoryCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_AttachmentFileType_Code",
                table: "AttachmentFileType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ChangeDate",
                table: "AuditLogs",
                column: "ChangeDate",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ChangedBy",
                table: "AuditLogs",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Entity",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_ActivityTypeId",
                table: "CrmActivityTable",
                column: "ActivityTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_ContactPersonRecId",
                table: "CrmActivityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_CustId",
                table: "CrmActivityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivityTable_OwnerId",
                table: "CrmActivityTable",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_CustAccount",
                table: "CrmContactPerson",
                column: "CustAccount");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_Department",
                table: "CrmContactPerson",
                column: "Department");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactPerson_Position",
                table: "CrmContactPerson",
                column: "Position");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeadTable_ConvertedToCustId",
                table: "CrmLeadTable",
                column: "ConvertedToCustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeadTable_StatusId",
                table: "CrmLeadTable",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_ContactPersonRecId",
                table: "CrmOpportunityTable",
                column: "ContactPersonRecId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_CustId",
                table: "CrmOpportunityTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_LeadId",
                table: "CrmOpportunityTable",
                column: "LeadId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_ResponsibleId",
                table: "CrmOpportunityTable",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StageId",
                table: "CrmOpportunityTable",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityTable_StatusId",
                table: "CrmOpportunityTable",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UQ__Customer__3E1CDC7C10EA81A3",
                table: "CustomerTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustTable_CustomerTypeId",
                table: "CustTable",
                column: "CustomerTypeId");

            migrationBuilder.CreateIndex(
                name: "UQ__Delivery__874D4E021ECC1034",
                table: "DeliveryTerms",
                column: "DeliveryTermCode",
                unique: true,
                filter: "[DeliveryTermCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_DEL_ParentDepartmentId",
                table: "Departments_DEL",
                column: "ParentDepartmentId");

            migrationBuilder.CreateIndex(
                name: "UQ_Departments_DepartmentCode",
                table: "Departments_DEL",
                column: "DepartmentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_DocumentType_Code",
                table: "DocumentType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeContracts_EmployeeId",
                table: "EmployeeContracts",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_DepartmentId",
                table: "Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_IsActive",
                table: "Employees",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_LocationId",
                table: "Employees",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_ManagerId",
                table: "Employees",
                column: "ManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_PositionId",
                table: "Employees",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "UQ_Employees_EmployeeCode",
                table: "Employees",
                column: "EmployeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSkills_EmployeeId",
                table: "EmployeeSkills",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSkills_SkillId",
                table: "EmployeeSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_Currency",
                table: "InventTable",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_CurrencyId",
                table: "InventTable",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_InventGroupId",
                table: "InventTable",
                column: "InventGroupId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_ItemId",
                table: "InventTable",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IDX_InventTable_VendorId",
                table: "InventTable",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_InventTable_InventTypeId",
                table: "InventTable",
                column: "InventTypeId");

            migrationBuilder.CreateIndex(
                name: "PK_InventTable",
                table: "InventTable",
                column: "RecId",
                unique: true)
                .Annotation("SqlServer:Clustered", true);

            migrationBuilder.CreateIndex(
                name: "UQ_ItemId",
                table: "InventTable",
                column: "ItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__InventTy__3E1CDC7C5BF44B7F",
                table: "InventTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_Category",
                table: "InvoiceAttachments",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_FileType",
                table: "InvoiceAttachments",
                column: "FileTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_InvoiceId",
                table: "InvoiceAttachments",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_SignatureUserId",
                table: "InvoiceAttachments",
                column: "SignatureUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceAttachments_UploadedBy",
                table: "InvoiceAttachments",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceLineStatus_Code",
                table: "InvoiceLineStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceLineType_Code",
                table: "InvoiceLineType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_DueDate",
                table: "InvoicePaymentSchedule",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_InvoiceId",
                table: "InvoicePaymentSchedule",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_PaymentMethodId",
                table: "InvoicePaymentSchedule",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePaymentSchedule_Status",
                table: "InvoicePaymentSchedule",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceStatus_Code",
                table: "InvoiceStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_InvoiceType_Code",
                table: "InvoiceType",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Locations_LocationCode",
                table: "Locations",
                column: "LocationCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_IsActive",
                table: "MenuItems",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_Order",
                table: "MenuItems",
                column: "OrderPosition");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_ParentId",
                table: "MenuItems",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_NumberSequence_CreatedBy",
                table: "NumberSequence",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_NumberSequence_ModifiedBy",
                table: "NumberSequence",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "UQ__OrderTyp__3E1CDC7C735BFDA7",
                table: "OrderTypeTable",
                column: "TypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentMethod_Code",
                table: "PaymentMethod",
                column: "MethodCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentScheduleStatus_Code",
                table: "PaymentScheduleStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PaymentStatus_Code",
                table: "PaymentStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTermsTable_CreatedBy",
                table: "PaymentTermsTable",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTermsTable_ModifiedBy",
                table: "PaymentTermsTable",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "UQ_Positions_PositionCode",
                table: "Positions_DEL",
                column: "PositionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProdOrderLine_WorkCenterResourceId",
                table: "ProdOrderLine",
                column: "WorkCenterResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjActivities_ProjId",
                table: "ProjActivities",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAttachments_ProjId",
                table: "ProjectAttachments",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Dates",
                table: "ProjectDocumentRelation",
                columns: new[] { "PlannedDate", "ActualDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Document",
                table: "ProjectDocumentRelation",
                columns: new[] { "DocumentType", "DocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDocumentRelation_Project",
                table: "ProjectDocumentRelation",
                columns: new[] { "ProjectId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTagLink_ProjId",
                table: "ProjectTagLink",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTagLink_TagId",
                table: "ProjectTagLink",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "UQ__ProjectT__BDE0FD1DD1D75F59",
                table: "ProjectTags",
                column: "TagName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_CurrencyCode",
                table: "ProjTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_CustId",
                table: "ProjTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ManagerId",
                table: "ProjTable",
                column: "ManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ParentProjId",
                table: "ProjTable",
                column: "ParentProjId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_PhaseId",
                table: "ProjTable",
                column: "PhaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjGroupId",
                table: "ProjTable",
                column: "ProjGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjId",
                table: "ProjTable",
                column: "ProjId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjPriority",
                table: "ProjTable",
                column: "ProjPriority");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjStatus",
                table: "ProjTable",
                column: "ProjStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_ProjType",
                table: "ProjTable",
                column: "ProjType");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_RiskLevelId",
                table: "ProjTable",
                column: "RiskLevelId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjTable_VendId",
                table: "ProjTable",
                column: "VendId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteOperation_WorkCenterId",
                table: "RouteOperation",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_AgreementId",
                table: "SalesAgreementLine",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_CreatedBy",
                table: "SalesAgreementLine",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_ItemId",
                table: "SalesAgreementLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_ModifiedBy",
                table: "SalesAgreementLine",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementLine_UnitId",
                table: "SalesAgreementLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_CreatedBy",
                table: "SalesAgreementStatus",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_IsActive",
                table: "SalesAgreementStatus",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_ModifiedBy",
                table: "SalesAgreementStatus",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementStatus_StatusCode",
                table: "SalesAgreementStatus",
                column: "StatusCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_AgreementId",
                table: "SalesAgreementTable",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_AgreementStatus",
                table: "SalesAgreementTable",
                column: "AgreementStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CreatedBy",
                table: "SalesAgreementTable",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CurrencyCode",
                table: "SalesAgreementTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_CustId",
                table: "SalesAgreementTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_DeliveryTermsId",
                table: "SalesAgreementTable",
                column: "DeliveryTermsId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ModifiedBy",
                table: "SalesAgreementTable",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_PaymentTerms",
                table: "SalesAgreementTable",
                column: "PaymentTerms");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ProjectId",
                table: "SalesAgreementTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_SalesOrderId",
                table: "SalesAgreementTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_SalesQuotationId",
                table: "SalesAgreementTable",
                column: "SalesQuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesAgreementTable_ValidDates",
                table: "SalesAgreementTable",
                columns: new[] { "ValidFromDate", "ValidToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_CustRecId",
                table: "SalesContacts_DEL",
                column: "RecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesContacts_DEL_CustId",
                table: "SalesContacts_DEL",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInteractions_ContactId",
                table: "SalesInteractions",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInteractions_CustId",
                table: "SalesInteractions",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInteractions_OwnerUserId",
                table: "SalesInteractions",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_CurrencyId",
                table: "SalesInvoiceLine",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Invoice",
                table: "SalesInvoiceLine",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Item",
                table: "SalesInvoiceLine",
                column: "ItemId",
                filter: "([ItemId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_LineTypeId",
                table: "SalesInvoiceLine",
                column: "LineTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Project",
                table: "SalesInvoiceLine",
                column: "ProjectId",
                filter: "([ProjectId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_SalesOrderLineId",
                table: "SalesInvoiceLine",
                column: "SalesOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_Status",
                table: "SalesInvoiceLine",
                column: "LineStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_TaxGroupId",
                table: "SalesInvoiceLine",
                column: "TaxGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceLine_UnitId",
                table: "SalesInvoiceLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceLine_InvoiceLine",
                table: "SalesInvoiceLine",
                columns: new[] { "InvoiceId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_CustId",
                table: "SalesInvoiceTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceDate",
                table: "SalesInvoiceTable",
                column: "InvoiceDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceStatus",
                table: "SalesInvoiceTable",
                column: "InvoiceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_InvoiceType",
                table: "SalesInvoiceTable",
                column: "InvoiceType");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_PaymentStatus",
                table: "SalesInvoiceTable",
                column: "PaymentStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_Project",
                table: "SalesInvoiceTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_SalesOrderId",
                table: "SalesInvoiceTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_Status",
                table: "SalesInvoiceTable",
                columns: new[] { "InvoiceStatus", "PaymentStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceTable_TaxCompliance",
                table: "SalesInvoiceTable",
                column: "TaxCompliance");

            migrationBuilder.CreateIndex(
                name: "UQ_SalesInvoiceTable_InvoiceId",
                table: "SalesInvoiceTable",
                column: "InvoiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_CustRecId",
                table: "SalesOpportunities",
                column: "RecId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOpportunities_CustId",
                table: "SalesOpportunities",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOpportunities_OwnerUserID",
                table: "SalesOpportunities",
                column: "OwnerUserID");

            migrationBuilder.CreateIndex(
                name: "IDX_SalesOrder_ExpectedShipDate",
                table: "SalesOrder",
                column: "ExpectedShipDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CreatedUser",
                table: "SalesOrder",
                column: "CreatedUser");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CurrencyCode",
                table: "SalesOrder",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CustId",
                table: "SalesOrder",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_ModifiedBy",
                table: "SalesOrder",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_OrderTypeId",
                table: "SalesOrder",
                column: "OrderTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_ProjId",
                table: "SalesOrder",
                column: "ProjId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_SalesOrderStatus",
                table: "SalesOrder",
                column: "SalesOrderStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_SalesRepId",
                table: "SalesOrder",
                column: "SalesRepId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_ClosedBy",
                table: "SalesOrderLine",
                column: "ClosedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_CreatedBy",
                table: "SalesOrderLine",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_InventGroupId",
                table: "SalesOrderLine",
                column: "InventGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_ItemId",
                table: "SalesOrderLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_ModifiedBy",
                table: "SalesOrderLine",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_QuotationLineId",
                table: "SalesOrderLine",
                column: "QuotationLineId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SalesCategoryId",
                table: "SalesOrderLine",
                column: "SalesCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_SalesOrderId",
                table: "SalesOrderLine",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLine_UnitId",
                table: "SalesOrderLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLineStatus_CreatedBy",
                table: "SalesOrderLineStatus",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLineStatus_ModifiedBy",
                table: "SalesOrderLineStatus",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "UC_SalesOrderLineStatus_StatusId",
                table: "SalesOrderLineStatus",
                column: "StatusId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderStatus_StatusCode",
                table: "SalesOrderStatus",
                column: "StatusCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SalesOrderStatus_StatusId",
                table: "SalesOrderStatus",
                column: "StatusId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_CreatedBy",
                table: "SalesQuotationLine",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_ItemId",
                table: "SalesQuotationLine",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_ModifiedBy",
                table: "SalesQuotationLine",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_QuotationId",
                table: "SalesQuotationLine",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationLine_UnitId",
                table: "SalesQuotationLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CreatedBy",
                table: "SalesQuotationTable",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CurrencyCode",
                table: "SalesQuotationTable",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_CustId",
                table: "SalesQuotationTable",
                column: "CustId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_DeliveryTermsId",
                table: "SalesQuotationTable",
                column: "DeliveryTermsId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_ModifiedBy",
                table: "SalesQuotationTable",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_PaymentTerms",
                table: "SalesQuotationTable",
                column: "PaymentTerms");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_ProjectId",
                table: "SalesQuotationTable",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_SalesOrderId",
                table: "SalesQuotationTable",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesQuotationTable_SalesQuotationStatus",
                table: "SalesQuotationTable",
                column: "SalesQuotationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodTable_CreatedBy",
                table: "ShippingMethodTable",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodTable_ModifiedBy",
                table: "ShippingMethodTable",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "UQ_TaxCompliance_Code",
                table: "TaxCompliance",
                column: "ComplianceCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroup_Active",
                table: "TaxGroup",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroup_Code",
                table: "TaxGroup",
                column: "TaxGroupCode");

            migrationBuilder.CreateIndex(
                name: "UQ_TaxGroup_Code",
                table: "TaxGroup",
                column: "TaxGroupCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroupDetail_TaxGroup",
                table: "TaxGroupDetail",
                column: "TaxGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxGroupDetail_Validity",
                table: "TaxGroupDetail",
                columns: new[] { "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_ProdOrderId",
                table: "WorkCard",
                column: "ProdOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_ProdOrderLineId",
                table: "WorkCard",
                column: "ProdOrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCard_WorkCenterId",
                table: "WorkCard",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardDowntime_WorkCardId",
                table: "WorkCardDowntime",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardMaterialUsage_WorkCardId",
                table: "WorkCardMaterialUsage",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardOperation_WorkCardId",
                table: "WorkCardOperation",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardQualityCheck_WorkCardId",
                table: "WorkCardQualityCheck",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCardStatusHistory_WorkCardId",
                table: "WorkCardStatusHistory",
                column: "WorkCardId");

            migrationBuilder.CreateIndex(
                name: "UQ__WorkCent__A25C5AA76DBBABF4",
                table: "WorkCenter",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterCalendar_WorkCenterId",
                table: "WorkCenterCalendar",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterCapability_WorkCenterId",
                table: "WorkCenterCapability",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenterResource_WorkCenterId",
                table: "WorkCenterResource",
                column: "WorkCenterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "BillOfMaterials");

            migrationBuilder.DropTable(
                name: "BOMLine");

            migrationBuilder.DropTable(
                name: "CompanyConfiguration");

            migrationBuilder.DropTable(
                name: "CompanyInfo");

            migrationBuilder.DropTable(
                name: "ContractTypeDictionary");

            migrationBuilder.DropTable(
                name: "CountryTable");

            migrationBuilder.DropTable(
                name: "CrmActivityTable");

            migrationBuilder.DropTable(
                name: "CrmOpportunityTable");

            migrationBuilder.DropTable(
                name: "CustInvoiceLine_DEL");

            migrationBuilder.DropTable(
                name: "CustInvoiceTable_DEL");

            migrationBuilder.DropTable(
                name: "EmployeeContracts");

            migrationBuilder.DropTable(
                name: "EmployeeSkills");

            migrationBuilder.DropTable(
                name: "InventBatchTable");

            migrationBuilder.DropTable(
                name: "InventDimTable");

            migrationBuilder.DropTable(
                name: "InventLocationTable");

            migrationBuilder.DropTable(
                name: "InventPalletTable");

            migrationBuilder.DropTable(
                name: "InventSerialTable");

            migrationBuilder.DropTable(
                name: "InventSiteTable");

            migrationBuilder.DropTable(
                name: "InvoiceAttachments");

            migrationBuilder.DropTable(
                name: "InvoicePaymentSchedule");

            migrationBuilder.DropTable(
                name: "Logs");

            migrationBuilder.DropTable(
                name: "MenuItems");

            migrationBuilder.DropTable(
                name: "NumberSequence");

            migrationBuilder.DropTable(
                name: "NumberSequnces");

            migrationBuilder.DropTable(
                name: "PriorityLevel");

            migrationBuilder.DropTable(
                name: "ProdIssue");

            migrationBuilder.DropTable(
                name: "ProdIssueLine");

            migrationBuilder.DropTable(
                name: "ProdOrderComponent");

            migrationBuilder.DropTable(
                name: "ProjActivities");

            migrationBuilder.DropTable(
                name: "ProjectAttachments");

            migrationBuilder.DropTable(
                name: "ProjectDocumentRelation");

            migrationBuilder.DropTable(
                name: "ProjectTagLink");

            migrationBuilder.DropTable(
                name: "PurchOrder");

            migrationBuilder.DropTable(
                name: "PurchOrderLine");

            migrationBuilder.DropTable(
                name: "Route");

            migrationBuilder.DropTable(
                name: "RouteOperation");

            migrationBuilder.DropTable(
                name: "SalesAgreementLine");

            migrationBuilder.DropTable(
                name: "SalesGroup");

            migrationBuilder.DropTable(
                name: "SalesInteractions");

            migrationBuilder.DropTable(
                name: "SalesInvoiceLine");

            migrationBuilder.DropTable(
                name: "SalesOpportunities");

            migrationBuilder.DropTable(
                name: "SalesOrderLineStatus");

            migrationBuilder.DropTable(
                name: "ShippingMethodTable");

            migrationBuilder.DropTable(
                name: "TaxGroupDetail");

            migrationBuilder.DropTable(
                name: "wmsInventLocationTable");

            migrationBuilder.DropTable(
                name: "WorkCardDowntime");

            migrationBuilder.DropTable(
                name: "WorkCardMaterialUsage");

            migrationBuilder.DropTable(
                name: "WorkCardOperation");

            migrationBuilder.DropTable(
                name: "WorkCardQualityCheck");

            migrationBuilder.DropTable(
                name: "WorkCardStatusHistory");

            migrationBuilder.DropTable(
                name: "WorkCenterCalendar");

            migrationBuilder.DropTable(
                name: "WorkCenterCapability");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "CrmActivityTypeTable");

            migrationBuilder.DropTable(
                name: "CrmContactPerson");

            migrationBuilder.DropTable(
                name: "CrmLeadTable");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStageTable");

            migrationBuilder.DropTable(
                name: "CrmOpportunityStatusTable");

            migrationBuilder.DropTable(
                name: "Skills");

            migrationBuilder.DropTable(
                name: "AttachmentCategory");

            migrationBuilder.DropTable(
                name: "AttachmentFileType");

            migrationBuilder.DropTable(
                name: "PaymentMethod");

            migrationBuilder.DropTable(
                name: "PaymentScheduleStatus");

            migrationBuilder.DropTable(
                name: "DocumentType");

            migrationBuilder.DropTable(
                name: "ProjectTags");

            migrationBuilder.DropTable(
                name: "WorkCenterGroup");

            migrationBuilder.DropTable(
                name: "SalesAgreementTable");

            migrationBuilder.DropTable(
                name: "SalesContacts_DEL");

            migrationBuilder.DropTable(
                name: "InvoiceLineType");

            migrationBuilder.DropTable(
                name: "InvoiceLineStatus");

            migrationBuilder.DropTable(
                name: "SalesInvoiceTable");

            migrationBuilder.DropTable(
                name: "SalesOrderLine");

            migrationBuilder.DropTable(
                name: "SystemUserX");

            migrationBuilder.DropTable(
                name: "TaxGroup");

            migrationBuilder.DropTable(
                name: "WorkCard");

            migrationBuilder.DropTable(
                name: "CrmDepartmentTable");

            migrationBuilder.DropTable(
                name: "CrmPositionTable");

            migrationBuilder.DropTable(
                name: "CrmLeadStatusTable");

            migrationBuilder.DropTable(
                name: "SalesAgreementStatus");

            migrationBuilder.DropTable(
                name: "InvoiceStatus");

            migrationBuilder.DropTable(
                name: "InvoiceType");

            migrationBuilder.DropTable(
                name: "PaymentStatus");

            migrationBuilder.DropTable(
                name: "TaxCompliance");

            migrationBuilder.DropTable(
                name: "InventGroupTable");

            migrationBuilder.DropTable(
                name: "SalesCategory");

            migrationBuilder.DropTable(
                name: "SalesQuotationLine");

            migrationBuilder.DropTable(
                name: "ProdOrder");

            migrationBuilder.DropTable(
                name: "ProdOrderLine");

            migrationBuilder.DropTable(
                name: "InventTable");

            migrationBuilder.DropTable(
                name: "SalesQuotationTable");

            migrationBuilder.DropTable(
                name: "UnitTable");

            migrationBuilder.DropTable(
                name: "WorkCenterResource");

            migrationBuilder.DropTable(
                name: "InventTypeTable");

            migrationBuilder.DropTable(
                name: "DeliveryTerms");

            migrationBuilder.DropTable(
                name: "PaymentTermsTable");

            migrationBuilder.DropTable(
                name: "SalesOrder");

            migrationBuilder.DropTable(
                name: "SalesQuotationStatus");

            migrationBuilder.DropTable(
                name: "WorkCenter");

            migrationBuilder.DropTable(
                name: "OrderTypeTable");

            migrationBuilder.DropTable(
                name: "ProjTable");

            migrationBuilder.DropTable(
                name: "SalesOrderStatus");

            migrationBuilder.DropTable(
                name: "CurrencyTable");

            migrationBuilder.DropTable(
                name: "CustTable");

            migrationBuilder.DropTable(
                name: "Employees");

            migrationBuilder.DropTable(
                name: "ProjGroup");

            migrationBuilder.DropTable(
                name: "ProjType");

            migrationBuilder.DropTable(
                name: "ProjectPhase");

            migrationBuilder.DropTable(
                name: "ProjectPrioryty");

            migrationBuilder.DropTable(
                name: "ProjectStatus");

            migrationBuilder.DropTable(
                name: "RiskLevel");

            migrationBuilder.DropTable(
                name: "VendTable");

            migrationBuilder.DropTable(
                name: "CustomerTypeTable");

            migrationBuilder.DropTable(
                name: "Departments_DEL");

            migrationBuilder.DropTable(
                name: "Locations");

            migrationBuilder.DropTable(
                name: "Positions_DEL");

            migrationBuilder.DropSequence(
                name: "AttachmentSequence");
        }
    }
}
