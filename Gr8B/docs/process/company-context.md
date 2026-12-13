# Spółki, członkostwo i kontekst (OP-01, TSK-009)

Zakres: [TSK-009 #60](https://github.com/webistapl/GR8B/issues/60), rodzic US-005. Pełny model praw i ekran przydziałów to US-035; propagacja kontekstu do odczytów, cache i zadań to TSK-010; spółkowe klucze i FK to TSK-011.

## Model

- `erp.Company`: RecId, `DataAreaId` (stały kod, wielkie litery i cyfry, 2-10 znaków, unikalny, bez edycji), nazwa, `IsActive`. Spółki nie są seedowane; brak spółki zastępczej i literału ESL.
- `erp.CompanyMembership`: spółka + `UserId` (logiczne odwołanie do `auth.AspNetUsers.Id`, bez FK między schematami, ADR-001), `CreatedDateTime`, `RevokedDateTime`. Cofnięcie zachowuje ślad; para (spółka, konto) jest unikalna. Członkostwo nie nadaje praw do operacji (US-035).
- Rola Admin zarządza listą spółek i członkami (`/Admin/Companies`), ale nie otrzymuje przez to dostępu do danych spółek: kontekst wymaga własnego członkostwa konta.
- Migracja: `AddCompanies` (erp). Stara historia i migracja auth bez zmian.

## Kontekst żądania

`ICompanyContext.ResolveAsync(allowRemembered)` ustala spółkę przy każdym żądaniu i sprawdza w bazie: spółka istnieje, jest aktywna i konto ma aktywne członkostwo. Cofnięcie działa od następnej operacji; wynik nie jest trzymany w ciasteczku ani sesji.

Źródła, w kolejności: nagłówek `X-Company` (AJAX), pole formularza `__Company`, parametr `?company=`. Odczyty (GET/HEAD) mogą użyć zapamiętanego wyboru (ciasteczko `gr8b.company`, tylko wskaźnik wygody). **Zapisy wymagają jawnej spółki w żądaniu**, czyli tej, w której otwarto formularz.

`[RequireCompany]` (filtr akcji):

| Sytuacja | Odczyt (GET) | Zapis (POST/...) |
|---|---|---|
| spółka jawna poprawna | działa | działa |
| spółka jawna bez członkostwa / nieznana / nieaktywna | 403 | 403 |
| brak spółki | przekierowanie do wyboru | 400 |
| zapamiętana spółka bez ważnego członkostwa | przekierowanie do wyboru | (nie używana) |

Brak członkostwa nigdy nie przechodzi na inną spółkę. Dwie karty: karta, która otworzyła formularz w spółce A, zapisuje w A (pole `__Company`, wstrzykiwane przez `CompanyContextFormTagHelper`; dla AJAX `company-context.js` dodaje `X-Company`), nawet jeśli druga karta przełączyła zapamiętany wybór na B. Zapis nigdy nie zamienia się na B po cichu.

Widoczny kontekst: wskaźnik w topbarze (`CompanyContext` view component) z kodem i nazwą spółki oraz linkiem do wyboru (`/Company/Select`).

## Czego ten PR celowo nie robi

- Nie dodaje `[RequireCompany]` do istniejących ekranów ERP: dane biznesowe nie mają jeszcze `DataAreaId` (TSK-011), a cache, lookupy i eksport (TSK-010) zmieniają się osobno. Do tego czasu istniejące ekrany działają jak wcześniej, a mechanizm jest gotowy do podpięcia atrybutem.
- Nie ustala praw do operacji w spółce ani ról biznesowych (US-035).
- Linki GET bez `?company=` w karcie używają zapamiętanego wyboru, więc po przełączeniu spółki w innej karcie nawigacja w pierwszej karcie pokaże widoczny (w topbarze) nowy kontekst; zapisy pozostają w spółce otwartego formularza.

## Dowody

Testy HTTP `CompanyContextTests` (dwie spółki, dwie „karty” na wspólnym ciasteczku, cofnięcie członkostwa, spółka nieaktywna, Admin bez członkostwa, administracja spółkami i członkami) oraz asercje PostgreSQL w teście migracji (unikalność kodu i pary, FK, `timestamptz` UTC). Tabele spółek na SQLite powstają z tych samych konfiguracji EF co produkcyjne.

## Odczyty, cache i zadania (TSK-010)

- **Cache:** jedynym miejscem na dane w pamięci podręcznej jest `ICompanyCache`. Dane spółkowe mają klucz `company:{RecId}:{nazwa}` i są czytane dopiero po weryfikacji członkostwa przy każdym wywołaniu, więc rozgrzany cache jednej spółki nie trafia do innej ani po cofnięciu dostępu. Słowniki wspólne trzeba jawnie oznaczyć `CompanyCacheScope.Shared`; domyślnie dane są spółkowe. Test źródłowy pilnuje, że `IMemoryCache` nie wraca poza `CompanyCache`.
- **Listy wyboru:** `DropdownProvider` ma jawną klasyfikację `Scopes`: wspólne tylko waluty i statusy ofert; klienci, projekty, zamówienia, warunki płatności i dostawy są spółkowe. Brak kontekstu = 400, brak dostępu = 403 (`CompanyContextExceptionFilter`), bez danych.
- **Ekrany:** `SalesQuotationTablesController` (jedyny konsument list) ma `[RequireCompany]`: GET bez spółki odsyła do wyboru, zapisy wymagają jawnej spółki.
- **Zadania i eksporty:** `ICompanyContext.BeginScope(dataAreaId, onBehalfOfAccountId)` daje jawny kontekst poza żądaniem. Ma pierwszeństwo przed żądaniem i nie dziedziczy spółki z niczego innego. Z kontem członkostwo jest sprawdzane przy każdym wywołaniu (cofnięcie w trakcie zadania zatrzymuje następne operacje); bez konta to zadanie systemowe (spółka istnieje i jest aktywna). W repozytorium nie ma jeszcze zadań w tle; mechanizm jest gotowy do użycia i przetestowany.
- **Czego nie ma:** wiersze danych nie mają jeszcze `DataAreaId` (TSK-011), więc zapytania nie filtrują po spółce; ten PR gwarantuje partycjonowanie cache i bramkę członkostwa, nie izolację zapytań. Konto wykonawcy zadania zostanie spięte z `IUserContextService` po scaleniu TSK-003.

## Klucze spółki i wersje dokumentów (TSK-011)

Zakres pierwszego, pionowego wycinka: oferta sprzedaży (`SalesQuotationTable`) oraz jej rodzice `CustTable` i `ProjTable`. Pozostałe dokumenty i tabele dostają `DataAreaId` w kolejnych taskach tej samej story (US-006); do tego czasu nie są izolowane.

- `DataAreaId` (wymagane, `varchar(10)`) na `CustTable`, `ProjTable` i `SalesQuotationTable`, z kluczem obcym do `erp.Company(DataAreaId)` (`ON DELETE RESTRICT`).
- Klucze alternatywne `(DataAreaId, RecId)` na `CustTable` i `ProjTable`; oferta ma złożone klucze obce `(DataAreaId, CustId)` i `(DataAreaId, ProjectId)`. PostgreSQL odrzuca więc klienta lub projekt innej spółki (23503), nieistniejący rekord (bez zastępczego id=0) i nieistniejącą spółkę. `ProjectId = NULL` jest dozwolone (MATCH SIMPLE).
- Token współbieżności oferty: kolumna systemowa `xmin` (`Version` w modelu, `IsRowVersion`). Formularz edycji przekazuje wersję, a zapis zmienionego w międzyczasie dokumentu kończy się kontrolowanym konfliktem: kontroler nie nadpisuje danych, pokazuje aktualny dokument i komunikat.
- Kontrolery `CustTables`, `ProjTables` i `SalesQuotationTables` mają `[RequireCompany]`, zapytania są zawężone do spółki kontekstu (`InCompany`), `DataAreaId` ustawia serwer przy utworzeniu i nie zmienia go edycja; aplikacja sprawdza też, że klient i projekt oferty należą do jej spółki (komunikat zamiast błędu bazy). Listy wyboru klientów i projektów są filtrowane po spółce.
- Migracja `CompanyOwnedDocuments` dodaje wymagane `DataAreaId`. Stosuj ją na pustych tabelach (baza od zera, bez danych biznesowych); tabele z wierszami muszą wcześniej dostać jawny kod spółki, inaczej klucz obcy odrzuci zmianę. Kolumna `xmin` nie jest tworzona migracją (kolumna systemowa).
- Poza zakresem: unikalność numerów (ProjId, nazwa projektu, QuotationId) nadal jest globalna, a numeracja używa stałej spółki `ESL` (TSK-013/014); pozostałe tabele z `CustId`/`ProjId` (zamówienia, faktury, aktywności CRM itd.) czekają na kolejne taski US-006.
- Dowody: `PostgreSqlCompanyKeysTests` (dwie spółki w jednej bazie: odrzucenie obcych i brakujących powiązań przez bazę, konflikt wersji na poziomie EF i kontrolera, zawężenie kontrolera do spółki i odmowa obcego klienta), uruchamiane w jobie CI PostgreSQL.


- `FK_ProjTable_CustTable` jest złożony `(DataAreaId, CustId)` -> `CustTable(DataAreaId, RecId)`; baza odrzuca projekt wskazujący klienta innej spółki (migracja `ProjectCustomerSameCompany`).
- `ProjTablesController`: listy klientów (formularz, filtr, wyszukiwarka `GetCustomers`) pochodzą wyłącznie z bieżącej spółki; `Create`/`Edit` odrzucają obcy `CustId` błędem walidacji przed zapisem.
- Test PostgreSQL `Project_customer_must_belong_to_the_same_company_in_lookup_application_and_database` (dwie spółki w jednej bazie).

## TSK-012: izolacja spółek w pozycjach i operacjach administracyjnych

- `SalesQuotationLine` ma `DataAreaId` (FK do `Company`) oraz złożony klucz obcy `(DataAreaId, QuotationId)` do nagłówka (alternatywny klucz `(DataAreaId, RecId)`): baza odrzuca pozycję pod nagłówkiem innej spółki, brakującym nagłówkiem lub brakującą spółką.
- `Version` (xmin) dla pozycji oferty, `Company` i `CompanyMembership`. `UpdateLineInline` wymaga wersji i zwraca 409 przy utracie aktualizacji; `AddLineAjax` i `UpdateLineInline` działają w zakresie bieżącej spółki (`404` dla cudzej pozycji).
- `CompaniesController`: `SetActive` przyjmuje `version`; konflikt współbieżności daje 409, a duplikat członkostwa (23505) jest traktowany idempotentnie.
- Migracja `CompanyLinesAndAdminTokens` zakłada puste tabele pozycji (jak migracja z TSK-011).
- Testy `PostgreSqlCompanyIsolationTests` działają na rzeczywistym PostgreSQL (dwie spółki w jednej bazie, bez EF InMemory). Testy SQLite nie sprawdzają współbieżności: kolumna `Version` ma tam tylko DDL-owy default.

### Poprawka review #144: token wersji wymagany w operacjach administracyjnych

- `SetActive`, `Grant` (istniejący wiersz) i `Revoke` wymagają `version` ze strony: brak tokenu = 400 bez zapisu, nieaktualny token = 409 (porównanie w kodzie i jako `OriginalValue`). Formularze listy spółek i członków odsyłają token wiersza (także cofniętego).
- Pierwsze nadanie członkostwa (brak wiersza) pozostaje idempotentne i nie wymaga tokenu; równoległy duplikat (23505) kończy się sukcesem.
- Test `Administrative_actions_require_the_version_of_the_page_and_refuse_stale_forms` wykonuje prawdziwe akcje kontrolera na PostgreSQL (brak tokenu, stara strona po nowszej operacji, aktualny token).

## TSK-015 (wycinek): kontakty klienta w spółce i formularze bez ukrytych RecId

- `CrmContactPerson` należy do spółki (`DataAreaId`, FK do `Company`) i do klienta tej samej spółki: złożony FK `(DataAreaId, CustAccount)` -> `CustTable(DataAreaId, RecId)` (migracja `CompanyOwnedContacts`; zakłada puste tabele kontaktów; usunięcie klienta z kontaktami jest zablokowane, `Restrict`). Token wersji `Version` (xmin).
- `CrmContactPersonsController` ma `[RequireCompany]`: odczyty i zapisy tylko w bieżącej spółce; lista klientów pokazuje `alias - nazwa` wyłącznie klientów spółki (bez RecId); obcy `CustAccount` jest odrzucany walidacją przed zapisem. Formularz przyjmuje tylko pola edytowalne (spółka, autor i daty ustawia serwer), edycja używa tokenu wersji (konflikt = komunikat, bez nadpisania).
- Wycofanie kontaktu to dezaktywacja (`DeleteConfirmed` ustawia `IsActive=false`), bez usunięcia wiersza: historia aktywności i szans pozostaje.
- Formularz klienta nie podstawia już `Country = 1` i `CustomerTypeId = 1`; brak słownika (kraje, rodzaje odbiorców) pokazuje czytelne ostrzeżenie, a brak wyboru rodzaju odbiorcy jest odrzucany.
- Poza zakresem tego wycinka (wymagają decyzji biznesowych lub kolejnych tasków): wykrywanie duplikatów klientów, przypisanie produktów/usług do spółki oraz rozdział typu towar/usługa od sposobu realizacji, spółkowość aktywności i szans odwołujących się do kontaktu (TSK-016..018). #66/US-008 pozostają otwarte.
## TSK-013: kontrakt numeracji dokumentów

- Jedyny kontrakt: `INumberSequenceService.GetNextNumberAsync(code, dataAreaId, employeeRecId)`. Usunięto niezaimplementowane przeciążenie `GetNextNumberAsync(string)` i stałą spółkę `ESL`; spółka pochodzi z `ICompanyContext` (projekty, oferty, faktura z zamówienia). Akcja `CreateInvoice` ma `[RequireCompany]`, bo zamówienia nie są jeszcze spółkowe (US-007/US-008).
- Numerator = para (`DataAreaId`, `Code`): unikalny indeks `UQ_NumberSequence_Company_Code`, FK `FK_NumberSequence_Company`, `CK_NumberSequence_NextNumber` (>= 1) i `CK_NumberSequence_Format` (jeden znacznik licznika). Kolumna `CompanyId` została przemianowana na `DataAreaId` (migracja `NumberSequencePerCompany`; numeratory ze spółką spoza `Company`, np. stare `ESL`, zablokują migrację, co jest zamierzone: dane testowe trzeba przypisać do istniejącej spółki).
- Format: dokładnie jeden znacznik licznika `{###}`–`{#########}` (szerokość z zerami) oraz opcjonalne znaczniki okresu `{yyyy}`, `{yy}`, `{MM}`, `{dd}`, `{MMdd}`, `{yyyyMMdd}`. Numerator z rocznym resetem musi mieć rok w formacie (inaczej po resecie powstają duplikaty); naruszenie to `NumberSequenceException`, bez zmiany licznika.
- Rezerwacja numeru jest niezależna od wywołującego (poprawka review #145/#146): jedna instrukcja `UPDATE ... RETURNING` na własnym połączeniu Npgsql, we własnej transakcji i poza ambient `TransactionScope` (`TransactionScopeOption.Suppress`). Nie dotyka trackera ani niezapisanych zmian kontekstu EF wywołującego, nie dołącza do transakcji dokumentu, a licznik jest zawsze świeży z bazy. Wycofanie dokumentu zostawia zużyty numer (luka dopuszczona).
- Brak numeratora dla spółki lub pusty kod spółki to `NumberSequenceException`: bez numeratora zastępczego. Reset i formatowanie używają jednej chwili (granica roku).
- Poza zakresem (TSK-014): ponowienia po konflikcie serializacji i test równoległego nadawania numerów. Konfiguracja numeratorów nadal wymaga zasilenia danymi (brak ekranu administracyjnego); decyzja o danych początkowych należy do właściciela.

## TSK-014: współbieżność numeracji

- Rezerwacja numeru (patrz TSK-013) to jedna instrukcja `UPDATE ... RETURNING` na własnym połączeniu i w krótkiej transakcji `READ COMMITTED`. Blokada wiersza numeratora ustawia równoległe żądania tej samej spółki i kodu w kolejkę (bez konfliktów serializacji), a numeratory różnych spółek się nie blokują. Rezerwacja nie korzysta z kontekstu EF wywołującego ani z jego transakcji (także ambient `TransactionScope`), więc nie gubi niezapisanych zmian dokumentu i nie widzi starego, śledzonego licznika.
- Chwilowe błędy PostgreSQL (`40001` serializacja, `40P01` zakleszczenie) powtarzają całą rezerwację do `MaxAttempts` = 5 razy z krótkim, rosnącym opóźnieniem; po wyczerpaniu błąd wraca do wywołującego, a licznik się nie zmienia. Inne błędy nie są ponawiane.
- **Luki są jawnie dopuszczone.** Numer zużyty przez żądanie, którego dokument się nie zapisał (wycofany `TransactionScope`) albo którego odpowiedź zginęła, pozostaje zużyty; ponowienie żądania dostaje kolejny numer. Numerator nie zapewnia idempotencji dokumentu: unikanie zdublowanych dokumentów przy ponowieniu formularza wymaga osobnej decyzji (kryterium US-007 nr 3 pozostaje otwarte).
- Reset roczny pod obciążeniem następuje jeden raz (pierwsze żądanie po zmianie roku), bez duplikatów `001`.
- Testy `PostgreSqlNumberConcurrencyTests`: 40 równoległych wywołań dla dwóch spółek (unikalne numery 1..20 w każdej, bez luk), reset roczny pod obciążeniem, wstrzyknięte błędy 40001/40P01 (ponowienie, wyczerpanie prób, brak ponowienia innych błędów). Niezależność od trackera, niezapisanych zmian i ambient transakcji oraz realny `SalesInvoiceService` są w `PostgreSqlNumberSequenceTests`.
