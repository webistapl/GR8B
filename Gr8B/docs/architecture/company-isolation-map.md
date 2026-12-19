# Mapa pozostałej izolacji spółek (US-005 / US-006)

Zadanie: [#150](https://github.com/webistapl/GR8B/issues/150), rodzice [US-005 #25](https://github.com/webistapl/GR8B/issues/25) i [US-006 #26](https://github.com/webistapl/GR8B/issues/26), taski [TSK-011 #62](https://github.com/webistapl/GR8B/issues/62), [TSK-012 #63](https://github.com/webistapl/GR8B/issues/63). Dokument analityczny: bez migracji i bez zmian aplikacji. **Nie uznaje US-005 za wykonane** i nie usuwa bramek story; zależności tasków rozstrzyga Codex.

Baza analizy: `origin/master` (`ac4ac36`) oraz otwarte PR-y #148, #152, #153, #154, #155 według stanu gałęzi z 16 grudnia 2026. Elementy z otwartych PR-ów są oznaczone jako *oczekujące na scalenie* i nie są dowodem wdrożenia.

## 1. Zakres już wdrożony na master

| Zakres | PR | Co jest egzekwowane |
|---|---|---|
| Kontekst spółki, członkostwo, `[RequireCompany]`, `ICompanyContext` | #134, #136 | Spółka z jawnego żądania lub zapamiętana, weryfikacja członkostwa na serwerze, pamięć podręczna tylko w obrębie żądania, zakres zadania w tle (`BeginScope`). |
| `CustTable`, `ProjTable`, `SalesQuotationTable`, `SalesQuotationLine`, `NumberSequence` | #143, #144 | Obowiązkowy `DataAreaId`, złożone FK przez klucze alternatywne (klient i projekt tej samej spółki, pozycja i oferta), numery unikalne w spółce, token wersji `xmin`, kontrolery z `.InCompany(...)`, administracja spółkami. |
| `CrmContactPerson` | #147 | `DataAreaId`, złożone FK do klienta, formularze bez ukrytych `RecId`. |
| Numeracja | #146 | Współbieżne nadawanie numerów i ponowienia alokatora (test samego alokatora, patrz p. 5). |

Weryfikacja stanu: `ICompanyOwned` implementuje wyłącznie sześć modeli z powyższej listy (`Gr8B/Models/Extensions`). Kontrolery używające kontekstu spółki: Company, CrmContactPersons, CustTables, ProjTables, SalesOrders, SalesQuotationTables.

## 2. Oczekujące na scalenie

| PR | Dostarczane | Uwagi do odbioru |
|---|---|---|
| #148 (TSK-019) | Pozycje oferty: walidacja rabatu i ceny, waluta dokumentu, trasy. | Brak nowej własności danych; dotyka `SalesQuotationLine` (już spółkowa). Wpływ: pozostaje odczyt przez ofertę spółki. Wymaga scalenia przed #151 i #152. |
| #152 (TSK-029) | Karta projektu z odnośnikami do zamówień i ofert. | Odnośniki niosą `company=` spółki projektu; test HTTP po przełączeniu spółki. Zależy od #148 i #153. |
| #153 (TSK-025) | Nagłówek `SalesOrder` ma `DataAreaId`, złożone FK klienta i projektu, numer unikalny w spółce i `xmin`. Znane trasy odczytu i zapisu pozycji sprawdzają własność nagłówka. | `SalesOrderLine` nadal nie ma własnego `DataAreaId` ani tokenu wersji. Odczyty poza kontrolerem zamówień wymagają oddzielnej oceny. |
| #155 (TSK-017) | `CrmOpportunityTable`, `CrmOpportunityStageHistory` spółkowe; słownik etapów **globalny**. | Rozbieżność ze specyfikacją (etapy per spółka) wymaga decyzji, p. 4. |
| #154 (US-036) | Zasoby statyczne, AJAX; usunięto stałą liczbę wiadomości. | Odczyty Home w `HomeController` są zakomentowane (nie są ścieżką wykonania), ale po odkomentowaniu czytają `SalesOrders` bez spółki. |
| #158 (TSK-016) | Wycofanie użytego klienta z kontrolą wersji i walidacja nowych powiązań w ofertach, projektach i kontaktach. | Zakres oczekuje na scalenie. Integracja wymaga uwzględnienia zmian #153 i #159. |
| #159 (TSK-018) | Aktywności CRM w spółce z `xmin` i złożonymi FK klienta, kontaktu i szansy. | Zakres oczekuje na scalenie i zależy od #155. Słownik typów pozostaje globalny. |

## 3. Luki: trasy i encje bez izolacji spółek

Legenda: **Dane** = proponowana własność (S spółkowe, G globalne, ? brak decyzji). **Klucze** = złożone FK / unikalność. **Test** = oczekiwany minimalny test dwóch spółek na jednej bazie PostgreSQL.

| Encje | Kontroler / trasy | Dane | Klucze i token wersji | Test izolacji |
|---|---|---|---|---|
| `SalesInvoiceTable`, `SalesInvoiceLine` | `SalesInvoiceTablesController` (Create/Edit/Delete/Details/Index) czyta `CustTables`, `ProjTables`, `SalesOrders`, `TaxCompliances` bez spółki | S | `DataAreaId`; FK do zamówienia/klienta/projektu złożone; numer unikalny w spółce; `Version` | Brak odczytu i zapisu cudzych faktur roboczych; odmowa cudzego zamówienia; utrata aktualizacji. Semantyka szkicu: US-017/018, nie stare flagi. |
| `CrmActivityTable`, `CrmActivityTypeTable` | `CrmActivityTablesController` czyta aktywności, klientów, kontakty, pracowników bez spółki | Aktywność S; typ aktywności ? | `DataAreaId`; FK do klienta i kontaktu złożone; `Version` | Odmowa kontaktu innego klienta i obcej spółki; TSK-018 po #155. |
| `CrmLeadTable`, `CrmLeadStatusTable`, `CrmPositionTable`, `CrmDepartmentTable` | brak kontrolera w repozytorium | Lead S; słowniki ? | `DataAreaId`, FK złożone | Dodać razem z pierwszym użyciem. |
| `PurchOrder`, `PurchOrderLine` | `PurchOrdersController` czyta `PurchOrders` bez spółki | S | `DataAreaId`; dostawca i projekt w tej samej spółce; numer unikalny w spółce; `Version` | Jak dla zamówień sprzedaży (TSK-043). |
| `VendTable` | `VendTablesController` | S (propozycja, wymaga potwierdzenia) | `DataAreaId`; unikalny alias w spółce | Kartoteka dostawców nie jest dziś rozstrzygnięta jako wspólna. |
| `InventTable` | `InventTablesController`, `ItemCardService`, wybór towaru w ofercie i zamówieniu | **Per spółka** (decyzja 4.1 z 19.12.2026): `DataAreaId`, `AK_InventTable_DataAreaId_RecId`, kod unikalny w spółce (`UQ_InventTable_Company_ItemId`) | Pozycje oferty i faktury: złożony FK `(DataAreaId, ItemId)`; pozycja zamówienia: trigger `TR_SalesOrderLine_ItemCompany`; spółka kartoteki i zamówienia stała (`TR_*_DataAreaIdImmutable`); token `xmin` | `PostgreSqlItemCardTests` (karta obcej spółki = 404, kod w dwóch spółkach, równoległy zapis kodu, odmowa obcej kartoteki w pozycjach, migracja danych). Pozycje umowy (`SalesAgreementLine`) i zakupu (`PurchOrderLine`) nie mają spółki w nagłówku: zgodność spółki zależy od #171 i modelu umów. |
| `InventGroupTable`, `InventTypeTable`, `UnitTable`, `CurrencyTable` | słowniki kartoteki | **? brak decyzji** (p. 4.2) | Do rozstrzygnięcia przez właściciela procesu | Słowniki pozostają wspólne do decyzji; kartoteka spółki wskazuje je zwykłym FK. |
| `Employee`, `EmployeeContract`, `EmployeeSkill`, `Skill` | `EmployeesController` brak; ścieżka przez `UserContextService` (łączenie konta z pracownikiem po e-mailu) | Pracownik S (D02), powiązanie konta jawne (US-035) | `DataAreaId`; unikalny e-mail w spółce; `Version` | Konto powiązane z pracownikiem właściwej spółki; wielu pracowników → odmowa. Zmiana wpływa na autorstwo w `AuditLog`. |
| `ProjectAttachment`, `InvoiceAttachment`, `AttachmentSequence`, kategorie | brak tras wydawania plików | Załącznik S | Plik w ścieżce spółki, kontrola spółki przy odczycie; hash i rozmiar | Pliki jako osobny PR: odczyt obcego załącznika = 404. |
| `ProjectPhase`, `ProjActivity`, `ProjectTag*`, `ProjectDocumentRelation`, słowniki projektowe | karta projektu (#152) | Fazy/aktywności/relacje S; słowniki projektowe ? | złożone FK do `ProjTable` | Po #152; test relacji dokument–projekt innej spółki. |
| `ProdOrder*`, `Bom*`, `Route*`, `WorkCenter`, `WorkCard*`, `WmsInventLocationTable`, `Inventory*` | brak tras | S/? | Zakres R3, nie wprowadzać wcześniej | Poza zakresem pierwszych PR-ów. |
| `AuditLog`, `Log` | `LogsController` (tylko Admin) | Dziennik globalny z polem spółki ? | `DataAreaId` opcjonalne; kto/kiedy/spółka | Administrator nie dostaje dostępu do danych biznesowych przez dziennik. |
| `SalesAgreement*`, `DeliveryTerm`, `PaymentTermsTable`, `ShippingMethodTable`, `TaxGroup*`, `TaxCompliance`, `CountryTable` | używane jako listy wyboru | **? brak decyzji**: słowniki wspólne czy spółkowe | — | Do czasu decyzji nie dodawać `DataAreaId` ani nie ukrywać pozycji per spółka. |

## 4. Dane o nieuzgodnionej własności (do decyzji właściciela procesu)

1. ~~**Kartoteka towarów** (`InventTable`): wspólna czy per spółka.~~ **Rozstrzygnięte 19.12.2026: osobna w każdej spółce** (migracja `InventTableCompany`). Grupy, typy i jednostki należą do słowników z p. 2.
2. **Waluty, kraje, jednostki, warunki płatności i dostawy, grupy podatkowe**: słowniki wspólne czy spółkowe. P06 dotyczy profilu walut i zaokrągleń, nie własności.
3. **Słownik etapów szansy** (`CrmOpportunityStageTable`): obecnie globalny w #155, specyfikacja mówi o słowniku per spółka.
4. **Dostawcy** (`VendTable`) i **typy aktywności CRM**.
5. **Pracownicy i konta**: konta Identity są globalne; powiązanie z pracownikiem spółki jest jawnie zaplanowane w US-035 (obecnie po adresie e-mail).

Do rozstrzygnięcia nie wolno zakładać wspólnej kartoteki towarów ani dopisywać `DataAreaId` na podstawie nazwy tabeli.

## 5. Braki numeracji (#64, #65)

- **Unikalność numerów w spółce**: wdrożona dla klientów, projektów, ofert i `NumberSequence` (#144), dla zamówień oczekuje na #153. Brak dla faktur roboczych, zamówień zakupu i aktywności.
- **Idempotencja tworzenia po utracie odpowiedzi**: test alokatora (#146) dowodzi współbieżnego nadawania i ponowień *numeru*, ale nie dokumentu. Brakuje klucza idempotencji lub deterministycznego odnalezienia dokumentu po ponowieniu (np. formularz niesie jednorazowy token tworzenia, a unikalny indeks `(DataAreaId, token)` zwraca istniejący dokument). Brakuje testu: dwa identyczne POST po „utracie odpowiedzi” tworzą jeden dokument i zużywają jeden numer.
- **Luki numeru**: do ustalenia, czy wycofana transakcja może zostawić lukę; specyfikacja musi to wskazać.
- **Wybór sekwencji per spółka i typ dokumentu**: konfiguracja istnieje, brak ekranu i testu zmiany formatu w trakcie ruchu (#64).

## 6. Pozostałe elementy poprzecznie

| Obszar | Stan | Propozycja |
|---|---|---|
| Cache | `IMenuService` cache'uje menu; kontekst spółki cache'uje wynik tylko w obrębie żądania (test w `CompanyCacheTests`). | Każdy nowy cache musi mieć klucz ze spółką i testem. |
| Pliki | Brak endpointów wydawania plików na master. | Wprowadzać tylko z kontrolą spółki i testem 404 dla obcej. |
| Eksport (Optima) | Poza zakresem do TSK-039. | Zakres spółki jest częścią manifestu eksportu i klucza idempotencji. |
| Zadania w tle | `ICompanyContext.BeginScope(...)` istnieje; brak zadań. | Zadanie bez jawnego zakresu spółki odmawia pracy. |
| `Home` (Dashboard) | Zapytania zakomentowane, w #154 usunięto stałą liczbę wiadomości. | Przed przywróceniem odczytów dodać spółkę i test. |
| `MessageController` | Dane demonstracyjne. | Oznaczone jako DEMO; usunąć lub zaprojektować per konto i spółka. |

## 7. Propozycja małych PR-ów na aktualnym masterze

Każdy PR: lista encji i tras, migracja z backfillem tylko dla danych deweloperskich (`tools/dev-seed-companies.sql`, bez operacji na bazie użytkownika), kryteria odmowy obcych referencji i utraty aktualizacji, test dwóch spółek na rzeczywistym PostgreSQL (`GR8B_POSTGRES_TEST_A`).

1. **#153 → master** (po poprawkach review): zamówienia i pozycje. Następnie #148, #151, #152 w tej kolejności.
2. **Faktury robocze (US-017/018)**: ~~spółkowość `SalesInvoiceTable/Line`, usunięcie odczytów bez spółki~~ — **wdrożone w TSK-011 (migracja `InvoicesPerCompany`)**: `DataAreaId` i `Version` na fakturze, `DataAreaId` na pozycji, złożone FK (klient, projekt, zamówienie, nagłówek pozycji, projekt pozycji), numer unikalny w spółce, kontroler w spółce z konfliktem wersji, spółka i autorstwo z serwera. Migracja `InvoiceLineSourceAndDraftForm`: pozycja niesie `SalesOrderId`, a złożone FK wiążą jej pozycję zamówienia z zamówieniem nagłówka tej samej spółki; oferta faktury ma złożony FK w spółce. Na istniejącej bazie migracja uzupełnia `SalesOrderId` pozycji z jej pozycji zamówienia i zatrzymuje się z opisem, jeśli źródło pozycji nie należy do zamówienia nagłówka albo oferta jest spoza spółki (takich danych nie poprawia automatycznie). Formularz roboczy przyjmuje tylko dane nagłówka (statusy i kwoty z serwera). Zgodność klienta, projektu i zamówienia jest trwałą regułą integralności (migracja `InvoiceSourceConsistency`, `InvoiceSourceIntegrity`): klient faktury = klient zamówienia i projekt faktury = projekt zamówienia (także brak projektu) wymuszają złożone FK do `SalesOrder` (`FK_SalesInvoiceTable_OrderCustomer`, `FK_SalesInvoiceTable_OrderProject`), a przypadki opcjonalne — faktura bez projektu przy zamówieniu z projektem oraz klient projektu (projekt bez klienta nie ogranicza faktury) — wyzwalacze na fakturze, zamówieniu i projekcie, które blokują wiersz źródła (`FOR SHARE`), więc równoległa zmiana źródła i zapis faktury szeregują się. Zmiana klienta/projektu zamówienia (edycja, potwierdzenie, przywrócenie warunków) i klienta projektu wskazywanych przez fakturę jest odrzucana z komunikatem. Migracja na istniejącej bazie zatrzymuje się z liczbą niezgodnych faktur, bez poprawiania danych. Decyzja po #183 (migracja `InvoiceRequiresOrderProject`): nowej faktury do zamówienia bez projektu nie można utworzyć ani podpiąć do takiego zamówienia (formularz, serwis tworzenia z zamówienia, wyzwalacz `CK_SalesInvoiceTable_OrderRequiresProject` na bazie). Istniejące faktury do zamówień bez projektu zostają bez automatycznych zmian i można je edytować bez zmiany zamówienia; potwierdzenie takiego zamówienia jest odrzucane z listą faktur, które użytkownik musi najpierw ręcznie rozwiązać (usunąć fakturę roboczą albo odłączyć ją od zamówienia). Dalej poza zakresem: stany i księgowanie faktury (US-017/018, `SettlementDraft`), FK pozostałych referencji bez obsługi (umowa, WZ, adres, kontakt, MPK).
3. **Aktywności CRM (TSK-018)**: po #155; `DataAreaId`, złożone FK do klienta i kontaktu, `Version`.
4. **Zakupy (TSK-043..)**: `PurchOrder/Line` i dostawcy po decyzji w p. 4.4.
5. **Pracownicy i powiązanie z kontem (US-035)**: `Employee.DataAreaId`, jawna tabela powiązania konta, test wielu spółek.
6. **Idempotencja tworzenia dokumentów (#65)**: token tworzenia dla ofert, zamówień, faktur roboczych.
7. **Załączniki**: ścieżka i kontrola spółki.
8. **Słowniki wspólne a spółkowe**: dopiero po decyzji z p. 4; do tego czasu bez zmian.

## 8. Zależności (propozycja dla Codexa)

- TSK-011 (#62) i TSK-012 (#63) mogą być domknięte tylko po p. 7.1–7.3; ukończenie fundamentu #60/#61 umożliwia analizę, ale nie spełnia kryteriów US-005.
- TSK-018, TSK-025 i TSK-029 nie powinny zamykać US-005, a US-005 powinno wskazywać p. 7 jako listę blokad.
- #64/#65: brak idempotencji dokumentu (p. 5) pozostaje otwarty mimo scalonego #146.
