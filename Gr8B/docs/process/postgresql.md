# PostgreSQL — pusta baza i jawne migracje

Zakres: TSK-008 / US-004. Decyzje: [ADR-001](../architecture/ADR-001-postgresql-ownership.md). Ten proces tworzy nową bazę; nie konwertuje używanej bazy MSSQL i nie przenosi historycznych danych.

## Konfiguracja

Utwórz pustą bazę PostgreSQL (testowane w CI: PostgreSQL 17). Dane połączenia dostarcz spoza Git przez `ConnectionStrings__DefaultConnection` i `ConnectionStrings__AuthConnection`; oba konteksty mogą używać tej samej fizycznej bazy. Konto stosujące migracje musi móc tworzyć schematy `auth`/`erp` i ich obiekty. Konto runtime dobierz oddzielnie do środowiska; nie zapisuj haseł w plikach wersjonowanych. Normalny start HTTP nie wykonuje migracji i nie tworzy kont.

Przed wykonaniem komend sprawdź host, port i nazwę docelowej bazy. Factories design-time wymagają jawnych zmiennych środowiskowych; nie pobierają automatycznie lokalnego connection stringa z używanej aplikacji i nie budują hosta HTTP. Brak zmiennej kończy narzędzie błędem.

## Generowanie i zastosowanie

Z katalogu `Gr8B/` (obok manifestu narzędzi):

```text
dotnet tool restore
dotnet ef --version
dotnet ef migrations script --context AuthDbContext --output auth.sql
dotnet ef migrations script --context AppDbContext --output erp.sql
```

Przejrzyj wygenerowane skrypty i docelową bazę, następnie zastosuj jawnie:

```text
dotnet ef database update --context AuthDbContext
dotnet ef database update --context AppDbContext
```

Powtórne zastosowanie nie tworzy kolejnych tabel ani kont. Każdy kontekst ma osobną historię migracji w swoim schemacie. Stary katalog `Migrations/` to wyłączone z kompilacji archiwum MSSQL; `updateDB.ps1` jest wyłączony. Nie używaj starego Remove-Migration -Force i nie wykonuj automatycznie aktualizacji przy starcie HTTP.

Pierwszego administratora tworzysz dopiero po migracjach osobnym uzgodnionym `--bootstrap-admin`; konfiguracja Bootstrap pochodzi spoza Git. Zwykła migracja nie seeduje administratora, spółki ESL, stawek VAT, profilu Optimy ani słownikowych RecId. Słowniki startują puste, gdy nie ma zatwierdzonego zestawu kodów; odpowiednie moduły dostarczą kontrolowaną konfigurację.

## Weryfikacja

`PostgreSqlModelTests` budują modele i generują SQL bez kontaktu z bazą. `PostgreSqlMigrationTests` wymagają dwóch niezależnych instancji, zmienne `GR8B_POSTGRES_TEST_A` i `GR8B_POSTGRES_TEST_B`. Odmawiają pracy na hostach innych niż localhost/127.0.0.1, bazach bez prefiksu gr8b_ i instancjach z już zastosowanymi migracjami. Są jawnie pomijane, gdy instancje nie są skonfigurowane — nie raportujemy tego jako dowodu PostgreSQL.

Job CI `PostgreSQL migrations (two isolated instances)` uruchamia dwa osobne kontenery. Tryb trust dotyczy wyłącznie jednorazowych kontenerów testowych na pętli zwrotnej runnera; nie jest konfiguracją staging/produkcji. Nie ma stałych haseł ani sekretów użytkownika. Testy stosują oba konteksty, ponawiają migracje, sprawdzają FK i indeksy, dokładne decimal, date/UTC i Include, a następnie odtwarzają konteksty także w przeciwnej kolejności. Wycofanie jednego kontekstu nie może usuwać tabel i danych drugiego. Testy nie wywołują EnsureDeleted ani DROP DATABASE.

```text
dotnet restore Gr8B.sln
dotnet build Gr8B/Gr8B.csproj --no-restore
dotnet test Gr8B.Tests/Gr8B.Tests.csproj
dotnet test Gr8B.Tests/Gr8B.Tests.csproj --filter Category=PostgreSQL
```

Lokalne testy SQLite nie zastępują dowodu kontenerowego. Nie deklarujemy wykonania testów macOS ARM64. US-005/US-035 i dalsze taski integralności pozostają bramkami przed rzeczywistymi danymi; ta migracja nie kończy izolacji spółek ani kontraktów sprzedaży. Test współbieżności administratora pozostaje w TSK-063.

## Logi i zakres zmian

Domyślny Serilog pisze na konsolę zamiast MSSQL. Konfiguracja zewnętrzna nie może nadal wskazywać usuniętego sinka MSSqlServer. Historyczna tabela `erp.Logs` pozostaje własnością AppDbContext dla zgodności kontrolera; nowy runtime nie zapisuje do niej automatycznie logów konsoli.

Precyzje numeric są kontraktem przechowywania, nie rozstrzygnięciem P06. Ilości zakupowe QtyOrdered/QtyRecieved oraz PackQty/PalletQty przechodzą z float/double na decimal(18,4), także w ViewModel; przybliżone wymiary fizyczne i procent postępu pozostają typami zastanymi. Zmiana providera nie naprawia zastanych workflow, pól autorstwa, reguł biznesowych i wszystkich dawnych typów ilości; kolejne story muszą egzekwować wymagania D01–D16. Nie należy traktować tego PR jako gotowego wydania produkcyjnego.

## Daty biznesowe i chwile zdarzeń

`PostgreSqlModelPolicy` nie zgaduje typu czasu z nazwy pola poza konwencją pól technicznych (`Created*`, `Modified*`, `Logged*`, `*DateTime`, `LastReset`, `StartTime`/`EndTime`, `ClockIn`/`ClockOut`, `DateTimeOffset`). Każde inne pole `DateTime` musi być jawnie wpisane do `BusinessDates` (data kalendarzowa → `date`) albo `UtcEventInstants` (chwila zdarzenia → `timestamp with time zone`, UTC). Nowe, niesklasyfikowane pole przerywa budowę modelu. Chwile zdarzeń spoza konwencji: `AuditLog.ChangeDate`, `WorkCardStatusHistory.ChangeDate`, `InvoiceAttachment.UploadedOn`, `ProjectAttachment.UploadedDate`, `WorkCard.LastUpdated`. Zastane pola `WorkCard.Planned*/Actual*`, `WorkCardOperation.CompletionDate`, `WorkCardQualityCheck.CheckDate`, `SalesOrderLine.*Date` i `ProdIssue.IssueDate` zachowują typ `date` do czasu decyzji procesowej (nie ma dla nich kodu zapisującego); zmiana typu wymaga nowej migracji.

Kod zapisujący znaczniki techniczne używa `DateTime.UtcNow` (Npgsql odrzuca `DateTime` w `Local` i `Unspecified` dla `timestamp with time zone`); dotyczy `InventTablesController` (`CreatedDateTime`, `ModifiedDateTime`, wpis `AuditLog`). Nie używamy `EnableLegacyTimestampBehavior` ani `SpecifyKind` dla wartości wprowadzonych przez użytkownika.

## Współbieżność ochrony ostatniego administratora (TSK-063)

`AdminAccessGuard` sprawdza warunki i zapisuje zmianę w jednej transakcji `Serializable`. Konflikt serializacji PostgreSQL (`40001`) lub zakleszczenie (`40P01`) wycofuje transakcję; guard ponawia całą operację z ponownym sprawdzeniem warunków najwyżej `AdminAccessGuard.MaxAttempts` (3) razy, a po wyczerpaniu zwraca `ConcurrencyConflict` bez zmian w bazie.

Test `PostgreSqlAdminGuardConcurrencyTests` (kategoria `PostgreSQL`) tworzy na instancji `GR8B_POSTGRES_TEST_A` bazę o losowej nazwie `gr8b_admin_*`, uruchamia dwie niezależne sesje i wstrzymuje obie po sprawdzeniu warunków, a przed zapisem (punkt synchronizacji `AfterChecksAsync`, bez `sleep`). Pokrywa wzajemne usunięcie i blokadę (wszystkie cztery warianty), obie strony jako administratorzy lub operatorzy spoza roli oraz dwie niezależne operacje przy trzech administratorach. Baza jest usuwana po teście; nigdy nie dotyka bazy użytkownika.
