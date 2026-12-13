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