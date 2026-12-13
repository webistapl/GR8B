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