# Mapa modeli przed migracją PostgreSQL

Baza inwentaryzacji: `d368c69` (master po #128/#129). Lista obejmuje wszystkie 116 jawnych DbSet AppDbContext, dodatkowe duplikaty oraz Identity. Decyzje: [ADR-001](ADR-001-postgresql-ownership.md). Nie jest to dowód istnienia tabel na PostgreSQL ani aktualny status taska.

| Model obecny | Decyzja | Właściciel docelowy | Uzasadnienie / zakres |
|---|---|---|---|
| AspNetRole | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetRoleClaim | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUser | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserClaim | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserLogin | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserToken | Scalić / wycofać starą encję | AuthDbContext / auth | Wyłącznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AttachmentCategory | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| AttachmentFileType | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| AuditLog | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| BillOfMaterial | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Bomline | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CompanyConfiguration | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CompanyInfo | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Company | Nowa (TSK-009) | AppDbContext / erp | Spółka z DataAreaId; patrz [company-context.md](../process/company-context.md) |
| CompanyMembership | Nowa (TSK-009) | AppDbContext / erp | Członkostwo konta (logiczne UserId, bez FK do auth) |
| ContractTypeDictionary | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CountryTable | Zachować | AppDbContext / erp | Kody słownikowe; wspólny zakres ma być jawny w US-005 |
| CrmActivityTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmActivityTypeTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmContactPerson | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmDepartmentTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmLeadStatusTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmLeadTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmOpportunityStageTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmOpportunityStatusTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CrmOpportunityTable | Zachować | AppDbContext / erp | Model kanoniczny dla pojęcia; bez kopiowania duplikatu |
| CrmPositionTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CurrencyTable | Zachować | AppDbContext / erp | Kody słownikowe; wspólny zakres ma być jawny w US-005 |
| CustTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CustomerTypeTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| DeliveryTerm | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| DocumentType | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Employee | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| EmployeeContract | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| EmployeeSkill | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventBatchTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventDimTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventGroupTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventLocationTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventPalletTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventSerialTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventSiteTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InventTypeTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoiceAttachment | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoiceLineStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoiceLineType | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoicePaymentSchedule | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoiceStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| InvoiceType | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Location | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Log | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| MenuItem | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| NumberSequence | Zachować | AppDbContext / erp | Model kanoniczny dla pojęcia; bez kopiowania duplikatu |
| NumberSequnce | Wycofać z aktywnego modelu | Brak | Duplikat albo nieużywana projekcja; patrz ADR |
| OrderTypeTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PaymentMethod | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PaymentScheduleStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PaymentStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PaymentTermsTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PriorityLevel | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdIssue | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdIssueLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdOrder | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdOrderComponent | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdOrderLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProdOrderView | Wycofać z aktywnego modelu | Brak | Duplikat albo nieużywana projekcja; patrz ADR |
| ProjActivity | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjGroup | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjType | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectAttachment | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectDocumentRelation | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectPhase | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectPrioryty | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectTag | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ProjectTagLink | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PurchOrder | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| PurchOrderLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| RiskLevel | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Route | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| RouteOperation | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesAgreementLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesAgreementStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesAgreementTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesCategory | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesGroup | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesInvoiceLine | Zachować | AppDbContext / erp | Baza dokumentu roboczego do US-017/018, nie zaksięgowana faktura |
| SalesInvoiceTable | Zachować | AppDbContext / erp | Baza dokumentu roboczego do US-017/018, nie zaksięgowana faktura |
| SalesOpportunity | Wycofać z aktywnego modelu | Brak | Duplikat albo nieużywana projekcja; patrz ADR |
| SalesOrder | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesOrderLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesOrderLineStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesOrderStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesQuotationLine | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesQuotationStatus | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| SalesQuotationTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| ShippingMethodTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| Skill | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| TaxCompliance | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| TaxGroup | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| TaxGroupDetail | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| UnitTable | Zachować | AppDbContext / erp | Kody słownikowe; wspólny zakres ma być jawny w US-005 |
| VActiveTaxGroup | Wycofać z aktywnego modelu | Brak | Duplikat albo nieużywana projekcja; patrz ADR |
| VendTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WmsInventLocationTable | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCard | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCardDowntime | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCardMaterialUsage | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCardOperation | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCardQualityCheck | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCardStatusHistory | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCenter | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCenterCalendar | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCenterCapability | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCenterGroup | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| WorkCenterResource | Zachować | AppDbContext / erp | Zachować strukturę; reguły procesu realizują właściwe story |
| CustInvoiceTable | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| CustInvoiceLine | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| CustInvoiceTableDel | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| CustInvoiceLineDel | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| NumberSequnces | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| SalesOpportunities | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| Gr8B.Extensions.SalesOrder | Wycofać / nie odkrywać konwencją | Brak | Nie tworzyć dodatkowych tabel dla martwego duplikatu |
| ApplicationUser + IdentityRole + claims/logins/tokens/UserRoles | Zachować | AuthDbContext / auth | Siedem tabel, globalne konta; bez Employee i domeny |
| ApplicationUser.Employee / EmployeeId | Wyłączyć z mapowania Identity | Powiązanie w US-005/035 | Pracownik należy do spółki, konto jest globalne |
| Eslabon/* | Pozostawić poza migracją | Poza Gr8B.sln | Bez usuwania, migracji i inicjalizacji spółki ESL |

Dane biznesowe z tej mapy wymagają spółkowego DataAreaId i właściwych FK w US-005. Dokumentacyjny ADR nie stanowi ukończenia izolacji spółek.
