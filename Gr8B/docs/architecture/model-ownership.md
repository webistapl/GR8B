# Mapa modeli przed migracj? PostgreSQL

Baza inwentaryzacji: `d368c69` (master po #128/#129). Lista obejmuje wszystkie 116 jawnych DbSet AppDbContext, dodatkowe duplikaty oraz Identity. Decyzje: [ADR-001](ADR-001-postgresql-ownership.md). Nie jest to dow?d istnienia tabel na PostgreSQL ani aktualny status taska.

| Model obecny | Decyzja | W?a?ciciel docelowy | Uzasadnienie / zakres |
|---|---|---|---|
| AspNetRole | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetRoleClaim | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUser | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserClaim | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserLogin | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AspNetUserToken | Scali? / wycofa? star? encj? | AuthDbContext / auth | Wy??cznie ASP.NET Core Identity; bez drugiego magazynu kont |
| AttachmentCategory | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| AttachmentFileType | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| AuditLog | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| BillOfMaterial | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Bomline | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CompanyConfiguration | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CompanyInfo | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ContractTypeDictionary | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CountryTable | Zachowa? | AppDbContext / erp | Kody s?ownikowe; wsp?lny zakres ma by? jawny w US-005 |
| CrmActivityTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmActivityTypeTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmContactPerson | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmDepartmentTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmLeadStatusTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmLeadTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmOpportunityStageTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmOpportunityStatusTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CrmOpportunityTable | Zachowa? | AppDbContext / erp | Model kanoniczny dla poj?cia; bez kopiowania duplikatu |
| CrmPositionTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CurrencyTable | Zachowa? | AppDbContext / erp | Kody s?ownikowe; wsp?lny zakres ma by? jawny w US-005 |
| CustTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CustomerTypeTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| DeliveryTerm | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| DocumentType | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Employee | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| EmployeeContract | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| EmployeeSkill | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventBatchTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventDimTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventGroupTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventLocationTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventPalletTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventSerialTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventSiteTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InventTypeTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoiceAttachment | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoiceLineStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoiceLineType | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoicePaymentSchedule | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoiceStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| InvoiceType | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Location | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Log | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| MenuItem | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| NumberSequence | Zachowa? | AppDbContext / erp | Model kanoniczny dla poj?cia; bez kopiowania duplikatu |
| NumberSequnce | Wycofa? z aktywnego modelu | Brak | Duplikat albo nieu?ywana projekcja; patrz ADR |
| OrderTypeTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PaymentMethod | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PaymentScheduleStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PaymentStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PaymentTermsTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PriorityLevel | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdIssue | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdIssueLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdOrder | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdOrderComponent | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdOrderLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProdOrderView | Wycofa? z aktywnego modelu | Brak | Duplikat albo nieu?ywana projekcja; patrz ADR |
| ProjActivity | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjGroup | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjType | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectAttachment | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectDocumentRelation | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectPhase | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectPrioryty | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectTag | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ProjectTagLink | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PurchOrder | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| PurchOrderLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| RiskLevel | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Route | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| RouteOperation | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesAgreementLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesAgreementStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesAgreementTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesCategory | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesGroup | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesInvoiceLine | Zachowa? | AppDbContext / erp | Baza dokumentu roboczego do US-017/018, nie zaksi?gowana faktura |
| SalesInvoiceTable | Zachowa? | AppDbContext / erp | Baza dokumentu roboczego do US-017/018, nie zaksi?gowana faktura |
| SalesOpportunity | Wycofa? z aktywnego modelu | Brak | Duplikat albo nieu?ywana projekcja; patrz ADR |
| SalesOrder | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesOrderLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesOrderLineStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesOrderStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesQuotationLine | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesQuotationStatus | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| SalesQuotationTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| ShippingMethodTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| Skill | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| TaxCompliance | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| TaxGroup | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| TaxGroupDetail | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| UnitTable | Zachowa? | AppDbContext / erp | Kody s?ownikowe; wsp?lny zakres ma by? jawny w US-005 |
| VActiveTaxGroup | Wycofa? z aktywnego modelu | Brak | Duplikat albo nieu?ywana projekcja; patrz ADR |
| VendTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WmsInventLocationTable | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCard | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCardDowntime | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCardMaterialUsage | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCardOperation | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCardQualityCheck | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCardStatusHistory | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCenter | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCenterCalendar | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCenterCapability | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCenterGroup | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| WorkCenterResource | Zachowa? | AppDbContext / erp | Zachowa? struktur?; regu?y procesu realizuj? w?a?ciwe story |
| CustInvoiceTable | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| CustInvoiceLine | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| CustInvoiceTableDel | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| CustInvoiceLineDel | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| NumberSequnces | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| SalesOpportunities | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| Gr8B.Extensions.SalesOrder | Wycofa? / nie odkrywa? konwencj? | Brak | Nie tworzy? dodatkowych tabel dla martwego duplikatu |
| ApplicationUser + IdentityRole + claims/logins/tokens/UserRoles | Zachowa? | AuthDbContext / auth | Siedem tabel, globalne konta; bez Employee i domeny |
| ApplicationUser.Employee / EmployeeId | Wy??czy? z mapowania Identity | Powi?zanie w US-005/035 | Pracownik nale?y do sp??ki, konto jest globalne |
| Eslabon/* | Pozostawi? poza migracj? | Poza Gr8B.sln | Bez usuwania, migracji i inicjalizacji sp??ki ESL |

Dane biznesowe z tej mapy wymagaj? sp??kowego DataAreaId i w?a?ciwych FK w US-005. Dokumentacyjny ADR nie stanowi uko?czenia izolacji sp??ek.
