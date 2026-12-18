# ADR-001 — nowa baza PostgreSQL i własność modeli

Status: **przyjęty** (historyczna propozycja zachowana poniżej): dokumentacja scalona w [#130](https://github.com/webistapl/GR8B/pull/130), fundament PostgreSQL i izolowane migracje w [#132](https://github.com/webistapl/GR8B/pull/132). Decyzja nie rozstrzyga własności słowników wspólnych ani kartoteki towarów; patrz [mapa izolacji spółek](company-isolation-map.md). Zakres: [TSK-007 #58](https://github.com/webistapl/GR8B/issues/58), [US-004 #24](https://github.com/webistapl/GR8B/issues/24). Baza analizy: master po #128/#129. Implementacja jest osobnym, zależnym PR TSK-008. Ten ADR nie potwierdza jeszcze wykonania migracji.

## Kontekst i decyzja

Zaczynamy od pustej bazy PostgreSQL Code First (D01), bez importu MSSQL. Zachowujemy modularny monolit. Dwa konteksty mają rozłączne schematy w tej samej bazie: `AuthDbContext` jest jedynym właścicielem `auth`, a `AppDbContext` jedynym właścicielem `erp`. Każdy ma własną tabelę `__EFMigrationsHistory` w swoim schemacie i własny katalog nowych migracji. Nie wykonujemy migracji ani bootstrapu przy starcie HTTP.

Schemat `auth` zawiera wyłącznie siedem tabel ASP.NET Core Identity. Konta, role i identyfikatory kont są globalne. Usuwamy z aktywnego modelu AppDbContext stare encje AspNetUser/AspNetRole i ich relacje; to nie jest drugi magazyn kont. Nawigacja ApplicationUser.Employee nie może konwencją wciągać całej domeny do AuthDbContext. Historyczne EmployeeId i Employee pozostają ewentualnie w CLR dla kompatybilności, ale nie są mapowane w Identity. Powiązanie konta z pracownikiem danej spółki będzie jawne w US-005/US-035. Numer pracownika nie jest identyfikatorem Identity i nie nadaje uprawnień.

Schemat `erp` obejmuje zachowane tabele domeny i techniczne słowniki, wskazane w [pełnej mapie](model-ownership.md). Konfiguracje są IEntityTypeConfiguration, nie kolejnym scaffoldingiem z używanej bazy. Nie zmieniamy masowo istniejących nazw dokumentów ani nie uznajemy istniejącego CRUD za implementację D01–D16.

## Pojęcia kanoniczne i wycofania

- Szansa: CrmOpportunityTable. SalesOpportunity/SalesOpportunities wycofujemy z aktywnego modelu. Nie kopiujemy między nimi danych.
- Numeracja: NumberSequence. NumberSequnce/NumberSequnces wycofujemy; logika transakcji i numeracja spółkowa pozostają zakresem US-006. AttachmentSequence jest oddzielną zachowaną sekwencją techniczną, nie zatwierdzonym numerem dokumentu.
- Dokument roboczy: istniejące SalesInvoiceTable/Line są techniczną bazą do przebudowy w US-017/US-018, a nie dziennikiem wystawionych faktur. Nie przenosimy CustInvoiceTable/Line ani wariantów Del. Docelową semantykę szkicu, akceptacji i eksportu wyznaczają D06/D07/D10/D14, nie stare flagi IsPosted/IsExported. Nie powstaje moduł księgowy ani KSeF.
- Nieużywane projekcje ProdOrderView i VActiveTaxGroup wycofujemy z modelu migracji. Nie tworzymy pustych ani zgadywanych definicji widoków na podstawie ich nazw. Nowe zapytania modułów mają jawny kontrakt i testy w ich story.
- Klasa Gr8B.Extensions.SalesOrder i BaseEntity.Recid nie są modelem zamówienia. Aktywny model używa Gr8B.Models.SalesOrder i klucza RecId; nie tworzymy drugiej tabeli konwencją.
- Eslabon jest poza Gr8B.sln i wdrożeniem Gr8B. Nie usuwamy go, nie migrujemy i nie interpretujemy literału ESL jako zaakceptowanej pierwszej spółki.

Wycofane klasy mogą pozostać w repozytorium jako nieaktywne źródła do osobnego porządkowania. Obowiązuje jawna lista wykluczeń modelu i test sprawdzający, że nie wracają konwencjami nawigacji. Stare migracje MSSQL pozostają archiwum wyłączonym z kompilacji, nie aktywną historią nowej bazy.

## Spółki i izolacja — granica tej zmiany

D02 obowiązuje wszystkie dokumenty, klientów, pracowników, zapasy, numerację, cache, eksport i zadania w tle. US-004 przygotowuje provider, właścicieli i pusty schemat; **nie udaje ukończenia US-005/US-035**. US-005 doda obowiązkowy stabilny DataAreaId, członkostwo i zweryfikowany kontekst spółki; US-035 nada prawa do operacji w spółce. Konta Identity pozostają globalne, a pracownik i dokument są spółkowe. Słowniki wspólne (np. kody krajów/walut/jednostek) muszą być jawnie odróżnione od spółkowych ustawień, nie rozszerzane dostępem Admin do wszystkich danych.

Przy wprowadzaniu DataAreaId: FK między danymi spółkowymi zawierają parę DataAreaId/RecId; unikalne numery są unikalne w spółce; odczyt, zapis, pliki, cache i eksport sprawdzają kontekst na serwerze. Nie seedujemy spółki zastępczej, nie wypełniamy brakującego DataAreaId literałem ESL. Przed przyjęciem rzeczywistych danych wymagany jest odbiór tych story. D04/D05 wymagają tego samego klienta i spółki dla projektu i jego wielu zamówień.

## Typy i defaults PostgreSQL

- DateOnly to `date`. Historyczne DateTime będące datą biznesową są zapisywane jako `date`; nie przyjmują semantyki znacznika UTC przez zmianę providera.
- Znaczniki techniczne Created*/Modified*/Logged*/...DateTime, LastReset oraz rzeczywiste chwile wykonania to `timestamp with time zone`, DateTime.Kind=Utc. DateTimeOffset (w tym blokada konta) ma offset zero. Bez EnableLegacyTimestampBehavior i bez globalnego oznaczania nieznanego czasu jako UTC.
- Decimal ma jawną precyzję zachowaną z konfiguracji. SQL Server money przechodzi na numeric(19,4); domyślna precyzja pozostałych decimal jest jawna. To kontrakt przechowywania, **nie zatwierdzenie P06/zaokrągleń Optimy**. Profile kalkulacji mają osobne zadania.
- Defaults SQL Server są zastępowane przez CURRENT_TIMESTAMP/CURRENT_DATE/gen_random_uuid()/literały PostgreSQL. Kolumny wyliczane zachowują wynik i są stored; filtry indeksów używają poprawnego cytowania PostgreSQL. Techniczne identyfikatory są identity, nie numerem dokumentu.

## Sposób odtworzenia i odbiór

TSK-008 dostarcza konfiguracje i osobne początkowe migracje auth/erp, factories design-time bez uruchamiania hosta, instrukcję jawnego zastosowania oraz testy na dwóch niezależnych kontenerach PostgreSQL. Testuje puste bazy, idempotentne ponowne Migrate, FK i indeksy, rozłączność właścicieli, brak wycofanych tabel, UTC/date/decimal i dozwolone Include. Nie wykonuje EnsureDeleted na bazie wskazanej przez operatora. Nie inicjalizuje kont; bootstrap z TSK-001 pozostaje osobną komendą z konfiguracją spoza Git.

Kontrolowane słowniki są tworzone tylko ze stabilnymi kodami znanymi w specyfikacji. Nie zgadujemy stawek VAT, numerów statusów, kursów, parametrów Optimy, kosztów ani produkcyjnego profilu walut. Jeśli takiego zatwierdzonego zestawu dla słownika nie ma, tabela startuje pusta i jest konfigurowana w odpowiednim story.

## Źródła i ograniczenia

[Procesy D01–D16](../analiza/04-procesy-docelowe-AX2012.md), [kontrakty operacji](../analiza/05-specyfikacja-operacji-sprzedazy-i-projektu.md), [audyt MOD-03–MOD-08](../analiza/03-audyt-kodu.md), [rozstrzygnięcia](../analiza/06-rozstrzygniecia-przegladu-Claude.md), [Npgsql: daty i UTC](https://www.npgsql.org/doc/types/datetime.html).

Decyzje P06–P09 pozostają otwarte. Licencja AutoMapper nie jest rozstrzygana przez zmianę bazy; obowiązek licencji pojawił się w wersji 15 ([upgrade guide](https://docs.automapper.io/en/stable/15.0-Upgrade-Guide.html)). Nie deklarujemy testu na macOS, importu w Optimie ani ukończenia procesów sprzedażowych na podstawie samego builda/migracji.
