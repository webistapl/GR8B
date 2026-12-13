# Wykonawca operacji i audyt (TSK-003)

Zakres: [TSK-003 #54](https://github.com/webistapl/GR8B/issues/54), rodzic US-002 (MOD-01, MOD-02, FUN-11). Zależne: US-005 (kontekst spółki, #134) i zadania w tle (TSK-010).

## Kontrakt `IUserContextService`

| Element | Znaczenie |
|---|---|
| `Actor(AccountId, AccountName)` | Konto Identity. `AccountId` to **tekst** (np. GUID), nigdy nie jest parsowany do `RecId`. |
| `Current` / `RequireActor()` | Konto z jawnego zakresu albo z zalogowanego żądania; bez dostępu do bazy. Brak konta: `ActorRequirementException`. |
| `GetEmployeeRecIdAsync()` | `Employee.RecId` powiązanego pracownika albo `null` (brak lub niejednoznaczność). |
| `RequireEmployeeRecIdAsync()` | Jak wyżej, ale brak powiązania to `ActorRequirementException` z czytelnym komunikatem. |
| `BeginScope(actor, employeeRecId)` | Jawny wykonawca poza żądaniem HTTP (zadanie w tle, polecenie, test); płynie z wykonaniem asynchronicznym, zwolnienie przywraca poprzedni. |

Konto (tekst) i pracownik (`RecId`) są odrębne. Nie ma wartości zastępczych: usunięto `0`, `11`, `555` i `666` w aktywnych ścieżkach (`InventTables`, `ProjTables`, `SalesOrders`, `SalesQuotationTables`, `NumberSequence` wywoływane z tych kontrolerów, serwis faktur). Literał spółki `"ESL"` w wywołaniach numeracji nie należy do tego zadania (US-005/US-006).

`ActorRequirementException` jest zamieniany globalnym filtrem na **403** z komunikatem (tekst lub JSON dla AJAX); operacja nie zapisuje niczego. `SalesOrders.CreateInvoice` przekazuje ją dalej zamiast pokazywać ogólny błąd.

## Powiązanie konta z pracownikiem

Do czasu jawnego powiązania (ADR-001: US-005/US-035) jest nim e-mail konta Identity równy `Employee.Email` (bez wielkości liter) wśród pracowników **aktywnych**. Wynik jest jednoznaczny tylko przy dokładnie jednym trafieniu; brak lub więcej trafień to brak powiązania i odmowa. Lookup używa własnego krótkotrwałego `AppDbContext`, więc wywołanie z `SaveChanges` nie wchodzi w rekurencję. To rozwiązanie tymczasowe i nie jest modelem praw.

## Audyt zapisu

- `AppDbContext` nie zależy już od `HttpContext` ani od `AuditMiddleware` (usunięty; parsował id konta do `long`). Autora encji `IAuditableEntity` ustala `IUserContextService`.
- Zapis encji audytowanej bez wykonawcy lub bez powiązania z pracownikiem jest odrzucany; nie ma po cichu pustego autora.
- Przy edycji `CreatedDateTime` i `CreatedBy` nie są nadpisywane, nawet gdy przyszły z formularza (`Update` na zbindowanej encji); `ModifiedBy`/`ModifiedDateTime` są aktualne.
- `AuditLog`: `ChangedBy` jest teraz nullable (pracownik), a nowa kolumna `ChangedByAccountId` (tekst, do 450 znaków, z indeksem) przechowuje konto. Migracja `AuditActorAccount`.
- Kolumny tekstowe autora (`ProjTable.CreatedBy/ModifiedBy`) przechowują **konto Identity**; kolumny `long` przechowują **pracownika (RecId)**.

## Zakres audytu (MOD-02) i poza zakresem

Automatyczny audyt pól tworzenia/modyfikacji obejmuje encje `IAuditableEntity` (dziś `CrmActivityTable`). Rozszerzenie na kolejne encje, historię zmian dokumentów i zadania w tle z jawną spółką to osobne zadania (US-002 pozostałe kryteria, TSK-010). Ten PR nie dodaje `[RequireCompany]`.

## Dowody

Testy: `ActorContextTests` (konto jako tekst, brak konta, brak/niejednoznaczne powiązanie, jawny zakres bez HTTP, odmowa 403 i sukces przez HTTP) oraz `PostgreSqlActorTests` na jednorazowej bazie PostgreSQL (audyt dla konta o GUID, ochrona pól utworzenia, odmowa dla konta bez pracownika i bez wykonawcy, magazyn powiązań: aktywny/nieaktywny/duplikat/wielkość liter) i rozszerzony test migracji (`InventTables` zapisuje pracownika i konto w `AuditLog`).

## Ścieżki edycji i konto wykonawcy

- Edycje (ProjTables, SalesQuotationTables, InventTables) ładują encję i kopiują tylko edytowalne pola; autor i data utworzenia nigdy nie pochodzą z formularza, a ModifiedBy/ModifiedDate ustawia serwer.
- CrmActivityTable zapisuje obok pracownika (CreatedBy/ModifiedBy) także konto Identity (CreatedByAccountId/ModifiedByAccountId), więc dwa konta powiązane z tym samym pracownikiem są rozróżnialne (migracja AuditAccountSnapshot).
- Poza zakresem (SEC-06): kontrolery CrmContactPersons, SalesInvoiceTables i CrmActivityTables nadal przyjmują CreatedBy w Bind.

## Historia utworzenia - dowody (TSK-004)

- Literały wykonawcy (0/11/555/666) zostały usunięte w TSK-003; w kodzie aplikacji nie ma ich już w ścieżkach zapisu.
- Testy PostgreSQL na jednorazowej bazie: `ProjTables.Create` w zadaniu bez HttpContext (autor = konto GUID jako tekst, `CreatedDate` UTC, numerator zapisuje pracownika), odmowa dla konta bez pracownika i bez wykonawcy (nic nie zapisane, numerator bez zmian), `ProjTables.Edit` i `SalesQuotationTables.Edit` z podrobionymi polami utworzenia (autor i data utworzenia bez zmian, modyfikacja z kontekstu), audyt `CrmActivityTable` dla dwóch kont i jednego pracownika.
- Poza zakresem: `SalesOrders` i `SalesInvoiceService` zapisują pracownika z kontraktu (bez literałów), ale nie mają osobnego pola konta; rozszerzenie audytu na dokumenty to osobne zadanie (US-002).
