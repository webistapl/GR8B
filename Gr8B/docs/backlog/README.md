# Gr8B — backlog realizacji

Opublikowane zgłoszenia: [indeks GitHub](GITHUB.md). Pierwsza praca: [US-001](https://github.com/webistapl/GR8B/issues/21) i [TSK-001](https://github.com/webistapl/GR8B/issues/52).

[GitHub Projects — Gr8B ERP](https://github.com/users/webistapl/projects/1) · [PR dokumentacji i backlogu](https://github.com/webistapl/GR8B/pull/114). Projekt jest prywatny; wymaga logowania na konto z dostępem.

Data: 12 grudnia 2026. Zakres zaakceptowany: D01–D16. Repozytorium: `webistapl/GR8B`.

**6 epików, 14 feature, 36 user stories i 67 tasków.** Trwały identyfikator łączy specyfikację ze zgłoszeniem GitHub. Źródło zakresu: [backlog.json](backlog.json). Rejestr wyniku publikacji: [github-sync.json](github-sync.json).

## Zasady pracy

- Epic wyznacza obszar, Feature wynik funkcjonalny, User Story odbieralny scenariusz, Task konkretny zakres techniczny.
- Wykonanie wymaga ukończonych zależności story i zadania. Ready oznacza możliwość rozpoczęcia, nie potwierdzenie dostępności zasobów zewnętrznych.
- P0: krytyczne bezpieczeństwo; P1: podstawowy proces i integralność; P2: późniejsza poprawa. Priorytet nie zastępuje kolejności zależności.
- P06–P09 są jawne i nie są zaakceptowane przez akceptację P01–P05.
- Claude Code implementuje pojedynczy task lub małe story w odrębnym PR, podaje identyfikatory i dowody. Codex wykonuje code review i peer review; odbiór biznesowy pozostaje po stronie użytkownika.
- Done wymaga kryteriów story, odpowiednich sprawdzeń i zamkniętych uwag blokujących.
- Poza backlogiem: ETL danych historycznych, KSeF, zaliczki, pełna księgowość, WMS/MRP i dokumenty zbiorcze wielu zamówień.

## Kolejność wydań

| Wydanie | Rezultat | Warunek odbioru |
|---|---|---|
| R0 | Bezpieczeństwo, platforma, pusta baza, spółki, kontrakt Optimy | Testy PostgreSQL i dostępu; dowody lub jawne przeszkody próby Optimy |
| R1 | CRM → oferta → zamówienie → projekt | Jedna konwersja, dwa zamówienia projektu, historia i kalkulacja |
| R2 | Częściowa realizacja → dokument roboczy → eksport | Brak podwójnego rozliczenia, rzeczywisty import, poprawne ponowienie |
| R3 | Zakupy, produkcja, praca i karty wykonania | Jawne źródła, ilości, brak automatycznej dostawy klientowi |
| R4 | Staging i OVH, backup/restore | Dowód wdrożenia i odtworzenia; uzgodnione RPO/RTO |

Wydania wyrażają kolejność dostarczania funkcji, nie daty ani estymaty. Próbę kontraktu Optimy rozpoczynamy w R0; jej wynik może zablokować finalną kalkulację i integrację, ale nie bezpieczeństwo ani model spółek.

## Pierwsze prace

| Kolejność | Story / pierwszy task | Zakres |
|---|---|---|
| 1 | US-001 / TSK-001 | Administracja i bootstrap — P0 |
| 2 | US-003 / TSK-005 | Platforma LTS i zależności |
| 3 | US-019 / TSK-037 | Zebranie warunków rzeczywistego importu Optimy; niezależnie od modernizacji |
| 4 | US-004 / TSK-007 | ADR modelu i kontekstów, następnie nowa baza |
| 5 | US-005, US-006, US-007 | Kontekst spółki, integralność/współbieżność i numeracja |

Pierwsza praca ma osobną [instrukcję dla Claude Code](CLAUDE-FIRST-TASK.md). TSK-038 (próba importu) nie jest ukończony bez dostępu do testowej firmy Optimy i dowodu wyniku.

Rozstrzygnięcia B/Q/U i granice pierwszego zadania: [rejestr przeglądu](../analiza/06-rozstrzygniecia-przegladu-Claude.md). Wczesne CI: US-033; staging: US-034; zatwierdzenie profilu: US-032; prawa operacji: US-035; zasoby UI: US-036.

## Epiki i feature

### EP-01 — Fundament ERP: bezpieczeństwo, Code First i spółki

| Feature | Zakres | User stories |
|---|---|---|
| FE-01 — Bezpieczna tożsamość i uprawnienia | Usunięcie luk administracji, domyślna autoryzacja, CSRF, prawdziwi autorzy i audyt. | US-001, US-002 |
| FE-02 — Wspierana platforma i migracje PostgreSQL | Aktualizacja platformy, własność Identity, model Code First i pełna inicjalizacja pustej bazy. | US-003, US-004 |
| FE-03 — Izolacja spółek i numeracja | Członkostwo, kontekst spółki, FK oraz bezpieczne sekwencje numerów. | US-005, US-006, US-007, US-035 |

### EP-02 — CRM i ofertowanie

| Feature | Zakres | User stories |
|---|---|---|
| FE-04 — Kartoteki CRM, szanse i aktywności | Spółkowe dane partnerów, kontaktów, szans i aktywności bez obowiązku projektu. | US-008, US-009 |
| FE-05 — Kalkulacja i wersje ofert | Jedna kalkulacja serwerowa, utrwalone wersje i konwersja zaakceptowanej oferty. | US-010, US-011, US-012, US-032 |

### EP-03 — Zamówienia, projekty i realizacja częściowa

| Feature | Zakres | User stories |
|---|---|---|
| FE-06 — Zamówienia i dzienniki potwierdzeń | Zamówienia ręczne i z oferty, projekt od potwierdzenia, historia zmian warunków. | US-013, US-014 |
| FE-07 — Karta projektu i dzienniki realizacji | Wiele zamówień w projekcie klienta, częściowe wykonanie i kontrolowane odwrócenia. | US-015, US-016 |

### EP-04 — Dokumenty robocze i eksport do Comarch ERP Optima

| Feature | Zakres | User stories |
|---|---|---|
| FE-08 — Szkice i zatwierdzone propozycje rozliczenia | Dokument z jednego zamówienia, snapshot oraz atomowe zajęcie wykonanych ilości. | US-017, US-018 |
| FE-09 — Kontrakt, paczki i wyniki Optimy | Weryfikacja rzeczywistego importu, niezmienne pliki, ponowienia i potwierdzanie wyników. | US-019, US-020, US-021 |

### EP-05 — Realizacja projektu: zakupy, produkcja i praca

| Feature | Zakres | User stories |
|---|---|---|
| FE-10 — Zakupy projektu | Zamówienia zakupu i częściowe odbiory bez księgowania zakupu. | US-022, US-023 |
| FE-11 — Produkcja na zamówienie | Proste operacje i komponenty, raport wykonania bez automatycznej dostawy klientowi. | US-024, US-025 |
| FE-12 — Zlecenia pracy i karty wykonania | Zadania samodzielne i produkcyjne, akceptacja faktycznie wykonanej pracy. | US-026, US-027 |

### EP-06 — Środowiska, CI i wdrożenie OVH

| Feature | Zakres | User stories |
|---|---|---|
| FE-13 — Środowisko przenośne i kontrola PR | Jednoznaczne uruchomienie lokalne, testy i wymagane sprawdzenia dla Claude Code. | US-028, US-029, US-033, US-036 |
| FE-14 — Wdrożenie i odtwarzanie na OVH | Kontrolowane migracje i wdrożenia, trwałe dane, monitorowanie oraz backup i restore. | US-030, US-031, US-034 |

## User stories — kontrakt odbioru

Stan wykonania pozostaje w GitHub Issues/Projects. Poniżej wersjonowana baza zakresu.

### US-001 — Zabezpiecz administrację i operacje MVC

**Feature:** FE-01 · **Priorytet:** P0 · **Wydanie:** R0 · **Start:** Ready

Jako administrator chcę, aby zarządzanie kontami i operacje biznesowe wymagały właściwych praw, a start aplikacji nie używał stałych poświadczeń.

**Zależności:** brak.

**Kryteria odbioru:**

1. Given anonimowy użytkownik, When wywołuje listę kont lub akcje Create/AssignRole/ResetPassword/DeleteUser, Then aplikacja wymaga logowania i nie zmienia danych.
2. Given zalogowany użytkownik bez prawa administracji, When zarządza kontami, Then otrzymuje odmowę; administrator może wykonać dozwoloną operację.
3. Given zapis z sesji cookie bez poprawnego tokenu CSRF, When wywołano chroniony POST, Then zapis zostaje odrzucony.
4. Given nowe uruchomienie, When nie skonfigurowano bezpiecznego bootstrapu, Then aplikacja nie tworzy administratora ze stałym hasłem.
5. Ochrona własnego konta i ostatniego aktywnego administratora działa na serwerze; współbieżność jest zweryfikowana w TSK-063 po US-004. US-001 pozostaje otwarta do odbioru tego kryterium.

**Taski:**

- **TSK-001 — Wprowadź autoryzację, CSRF i kontrolowany bootstrap.** Zabezpiecz główny UserController oraz pozostałe niechronione operacje, ujednolić role i wyjątki publiczne; usuń stałe hasło z Program.cs. Nie zmieniaj istniejących haseł na używanej bazie. Odbiór: Brak stałych poświadczeń; wszystkie zapisy administracyjne mają kontrolę praw i CSRF. Publiczny layout nie odczytuje danych biznesowych; logi chroni SystemAdministration, konta UserAdministration. Obie polityki wymagają teraz Admin. Bootstrap jest oddzielną jawną komendą z Bootstrap:Enabled domyślnie false; zwykły start nie seeduje kont/ról. Ochrona własnego konta i ostatniego administratora oraz sekwencyjne dowody są w zakresie; test PostgreSQL jest odroczony do TSK-063. Zależności: brak.
- **TSK-002 — Zweryfikuj macierz anonimowy/użytkownik/admin w izolowanym hoście.** Dodaj istotne testy HTTP dla faktycznych tras i bootstrapu z izolowanymi testowymi magazynami tożsamości; nie uruchamiaj inicjalizacji na bazie użytkownika. Odbiór: Przechodzą scenariusze dostępu i CSRF, istniejące logowanie/wylogowanie pozostaje sprawne. Testy obejmują także Home, Message, SalesOrderLine i jawne anonimowe wyjątki Error; odroczony dowód PostgreSQL ma osobny TSK-063. Zależności: TSK-001.
- **TSK-063 — Zweryfikuj ochronę ostatniego administratora przy współbieżności PostgreSQL.** Po US-004 dodaj testy równoczesnych operacji odbierających dostęp administracyjny na izolowanym PostgreSQL; uzupełnij TSK-002 bez budowania tymczasowego SQL Server. Odbiór: Osobne sesje i transakcje, zsynchronizowane operacje usunięcia/blokady/odebrania roli (także wariant mieszany) nie odbierają dostępu wszystkim aktywnym administratorom. Odrzucona operacja nie zostawia częściowych zmian; ponowienia ponownie sprawdzają warunki i mają ograniczony zakres. PR zawiera SHA, komendę, wersję PostgreSQL i wynik; SQLite/EF InMemory nie zastępuje testu. US-001 pozostaje otwarta do odbioru tego taska. Zależności: US-004, TSK-002.

**Poza zakresem:**

- Migracja schematu oraz publikacja produkcyjna.

**Powiązane ustalenia analizy:** SEC-01, SEC-02, SEC-03, SEC-04, SEC-05, SEC-07.

### US-002 — Ustal autora operacji i wiarygodny audyt

**Feature:** FE-01 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako właściciel procesu chcę widzieć prawdziwe konto i pracownika odpowiedzialnego za zmiany, również poza żądaniami HTTP.

**Zależności:** US-001, US-004.

**Kryteria odbioru:**

1. Given konto Identity o nienumerycznym id, When zapisuje dokument, Then audyt zapisuje właściwe konto bez parsowania id do RecId.
2. Given operacja wymagająca pracownika bez powiązania, When jest wykonywana, Then następuje czytelna odmowa, bez zastępczych 0/11/666.
3. Given edycja, When zapisano modyfikację, Then data i autor utworzenia pozostają bez zmian, a autor/czas modyfikacji są aktualne.
4. Given zadanie w tle, When wykonuje operację, Then ma jawny kontekst wykonawcy i spółki oraz zapis historii.

**Taski:**

- **TSK-003 — Rozdziel konto, pracownika i kontekst wykonawcy.** Opracuj wspólny kontrakt użytkownika i audytu, usuń zastępcze id w aktywnych ścieżkach; nie opieraj audytu wyłącznie na HttpContext. Odbiór: Konto string i pracownik RecId są odrębne; wszystkie objęte operacje używają tego samego kontraktu. Zależności: US-001, US-004.
- **TSK-004 — Zabezpiecz historię utworzenia i zapisy audytu.** Napraw nadpisywanie CreatedDate projektu, literal autorstwa i zakres audytowania; sprawdź edycję i zadanie bez HTTP. Odbiór: Testy zachowania historii obejmują konto string, brak pracownika i wykonanie w tle. Zależności: US-001, US-004, TSK-003.

**Powiązane ustalenia analizy:** MOD-01, MOD-02, FUN-11.

### US-003 — Uruchom aplikację na uzgodnionym .NET LTS

**Feature:** FE-02 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Ready

Jako programista chcę powtarzalnego builda na .NET 10 LTS i zgodnych zależnościach EF/Npgsql, bez starych EF6 i Identity 2.x.

**Zależności:** brak.

**Kryteria odbioru:**

1. Given czysty checkout i zadeklarowany SDK, When wykonano restore/build, Then build przechodzi i wersja SDK jest przypięta.
2. Given używane zależności, When wykonano aktualny audyt, Then usunięto stare EF6/Identity i rozstrzygnięto zgłoszone advisory AutoMapper.
3. Given pliki narzędzi, When odtworzono dotnet tools, Then wersje EF CLI odpowiadają przyjętej platformie.
4. Instrukcja obejmuje instalację SDK .NET 10 na Windows/macOS ARM64 i build Linux; wynik dla platformy deklaruje się dopiero po rzeczywistym wykonaniu.

**Taski:**

- **TSK-005 — Przypnij SDK i ujednolić zależności platformy.** Dodaj global.json i aktualizuj csproj/narzędzia do zgodnej linii; usuń System.Data.Entity i nieużywane stare biblioteki tożsamości. Odbiór: Restore i build działają bez zależności .NET Framework odziedziczonych po Identity 2.x. Zapisz SHA, komendę i log builda jako bazę ostrzeżeń; wynik przyrostowy nie zastępuje pełnego pomiaru. Zależności: brak.
- **TSK-006 — Sprawdź regresje mapowań i audyt paczek.** Zweryfikuj rzeczywiste mapowania używane przez MVC oraz advisory; przy zmianie biblioteki mapującej opisz wpływ i licencję. Odbiór: W PR są wyniki świeżego audytu, builda i istotnych sprawdzeń mapowania. Zależności: TSK-005.

**Poza zakresem:**

- Automatyczna masowa aktualizacja wszystkich bibliotek UI.

**Powiązane ustalenia analizy:** OPS-01, OPS-07.

### US-004 — Odtwórz pustą bazę PostgreSQL z Code First

**Feature:** FE-02 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako operator chcę utworzyć kompletną nową bazę z kontrolowanych migracji, ze spójnym modelem dokumentów i jednoznaczną własnością Identity.

**Zależności:** US-003.

**Kryteria odbioru:**

1. Given pusta baza PostgreSQL, When zastosowano migracje, Then powstają wymagane tabele, FK, indeksy i kontrolowane dane słownikowe.
2. Given modele dwóch kontekstów, When sprawdzono skrypty, Then każda tabela ma jednego właściciela, a migracje nie usuwają tabel drugiego kontekstu.
3. Given nowy model, When porównano pojęcia, Then wskazano kanoniczne szanse, dokumenty robocze i numerację bez przenoszenia martwych duplikatów.
4. Given przechowywane daty i kwoty, When zapisano i odczytano próbki, Then UTC/date/decimal działają zgodnie z kontraktem PostgreSQL.

**Taski:**

- **TSK-007 — Zatwierdź ADR modelu i własności kontekstów.** Przygotuj mapę zachować/scalić/wycofać, uwzględnij D01–D16 i DataAreaId, konta globalne i spółkowe dane; zapisz ADR przed migracjami. Wskaż Eslabon jako projekt poza Gr8B.sln i zakresem wdrożenia; bez usuwania/migracji. Literał ESL nie stanowi decyzji o firmie startowej. Odbiór: ADR i mapa tabel eliminują konflikt AppDbContext/AuthDbContext oraz duplikaty modeli. Zależności: US-003.
- **TSK-008 — Dodaj konfiguracje EF, nową historię migracji i próbę odtworzenia.** Użyj IEntityTypeConfiguration i Npgsql; przenieś defaults/sekwencje, usuń zależności SQL Server z aktywnego modelu; starych migracji nie uruchamiaj na nowej bazie. Odbiór: Migracje odtwarzają bazę PostgreSQL w kontenerze dwukrotnie w niezależnych instancjach; brak wymogu starego MSSQL. Zależności: US-003, TSK-007.

**Poza zakresem:**

- Transfer historycznych danych MSSQL, ETL i automatyczne zastosowanie na istniejącej bazie.

**Powiązane ustalenia analizy:** MOD-03, MOD-04, MOD-05, MOD-06, MOD-07, MOD-08.

### US-005 — Pracuj w spółce z kontrolą członkostwa

**Feature:** FE-03 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako użytkownik chcę wybrać dozwoloną spółkę i mieć pewność, że listy, formularze i zadania zachowują właściwy kontekst.

**Zależności:** US-001, US-004.

**Kryteria odbioru:**

1. Given członkostwo tylko w A, When wskazano spółkę B lub jej RecId w żądaniu, Then operacja jest odrzucona.
2. Given otwarte karty A i B, When zapisano kartę A, Then dane nie zostają przypisane do B.
3. Given brak lub cofnięte członkostwo, When wykonano kolejną operację, Then nie ma domyślnej zastępczej spółki.
4. Given lookup/cache/eksport, When zmieniono spółkę, Then nie ujawniają danych poprzedniej spółki.

**Taski:**

- **TSK-009 — Dodaj spółki, członkostwo i formularz wyboru kontekstu.** Zaimplementuj spółki, członkostwo, widoczny kontekst i walidację po stronie serwera. Pełny model praw i ekran przydziałów należą do US-035. Odbiór: OP-01 działa dla dwóch spółek oraz dwóch kart przeglądarki. Zależności: US-001, US-004.
- **TSK-010 — Przenieś kontekst do odczytów, cache i zadań.** Usuń globalne klucze cache danych spółkowych, dodaj jawny kontekst zadań i przetestuj cofnięcie dostępu. Odbiór: Testy obejmują lookup, rozgrzany cache, brak członkostwa i brak kontekstu. Zależności: US-001, US-004, TSK-009.

**Powiązane ustalenia analizy:** DAT-06.

### US-006 — Egzekwuj integralność i współbieżność dokumentów spółki

**Feature:** FE-03 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako właściciel danych chcę, aby baza blokowała obce powiązania i aby nowsza edycja nie była nadpisywana.

**Zależności:** US-004, US-005.

**Kryteria odbioru:**

1. Given dokument A, When ustawiono klienta/projekt/pozycję źródłową B, Then zapis odrzuca aplikacja oraz ograniczenia bazy.
2. Given dwie edycje tej samej wersji, When druga jest zapisywana po pierwszej, Then występuje kontrolowany konflikt.
3. Given wymagane relacje, When podano nieistniejący rekord, Then nie powstaje sierota ani zastępczy id=0.
4. Given katalogi danych startowych, When utworzono dwie spółki, Then test izolacji nie polega na różnych środowiskach/bazach.

**Taski:**

- **TSK-011 — Dodaj spółkowe klucze, FK i wersje dokumentów.** Wprowadź alternatywne klucze (DataAreaId,RecId), złożone FK i token współbieżności dla aktywnych dokumentów. Odbiór: PostgreSQL odrzuca referencje między spółkami i obsługuje konflikt wersji. Zależności: US-004, US-005.
- **TSK-012 — Zweryfikuj izolację na rzeczywistym PostgreSQL.** Dodaj testy zapisu obcych referencji oraz utraty aktualizacji, także dla pozycji i operacji administracyjnych. Odbiór: Testy używają tej samej bazy i dwóch spółek, bez polegania na EF InMemory. Zależności: US-004, US-005, TSK-011.

**Powiązane ustalenia analizy:** DAT-04, DAT-05, DAT-06.

### US-007 — Nadaj numery dokumentów osobno w każdej spółce

**Feature:** FE-03 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako użytkownik chcę unikalny, trwały numer dokumentu także przy równoległych operacjach i ponowieniu żądania.

**Zależności:** US-004, US-005, US-006.

**Kryteria odbioru:**

1. Given dwa równoległe żądania w A, When generują numery, Then nie uzyskują tego samego numeru dokumentu.
2. Given spółki A i B, When używają własnej sekwencji, Then konfiguracja i liczniki są oddzielne.
3. Given ponowienie tej samej operacji, When dokument już istnieje, Then zwracany jest ten sam wynik, bez duplikatu.
4. Given awaria lub reset roczny, When odtworzono operację, Then zachowano unikalność i nie użyto ponownie nadanego numeru.

**Taski:**

- **TSK-013 — Ujednolić kontrakt numeracji i konfigurację sekwencji.** Zastąp niezaimplementowane przeciążenie, określ okres/format/reset i unikalne ograniczenia; nie używaj stałej spółki ESL. Odbiór: Wszystkie aktywne dokumenty korzystają z jednego jawnego kontraktu spółkowego. Zależności: US-004, US-005, US-006.
- **TSK-014 — Sprawdź transakcje, retry i równoległe nadawanie numerów.** Zweryfikuj konflikty serializacji i zakres jednostki pracy, scenariusz resetu i ponowienie po utracie odpowiedzi. Odbiór: Testy PostgreSQL wykazują brak kolizji; ewentualne luki numerów są jawnie dopuszczone. Zależności: US-004, US-005, US-006, TSK-013.

**Powiązane ustalenia analizy:** FUN-01, DAT-01, DAT-03.

### US-008 — Utrzymuj klientów, kontakty i kartoteki handlowe spółki

**Feature:** FE-04 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako handlowiec chcę wybrać poprawnego klienta/potencjalnego klienta, kontakt i towar/usługę bez wpisywania technicznych identyfikatorów.

**Zależności:** US-002, US-006, US-007.

**Kryteria odbioru:**

1. Given klient i kontakty A, When wybierano kontakt, Then lista zawiera właściwą firmę, a podstawienie obcego kontaktu jest odrzucone.
2. Given kartoteka użyta w dokumentach, When jest wycofywana, Then historia pozostaje i nie wykonuje się niekontrolowanego usunięcia.
3. Given nowa spółka, When otwarto formularz, Then brak słownika daje czytelną informację, nie domyślne RecId=1.
4. Given produkty, When określono typ, Then towar/usługa jest odrębny od sposobu realizacji zakup/produkcja/praca.

**Taski:**

- **TSK-015 — Zbuduj spółkowe karty i lookupy klienta, kontaktu i produktu.** Zachowaj układ list/kart AX, stany aktywności i wykrywanie potencjalnych duplikatów; napraw obowiązkowe pola i dropdowny. Odbiór: Użytkownik tworzy dane bez znajomości RecId i bez obcych referencji. Zależności: US-002, US-006, US-007.
- **TSK-016 — Zabezpiecz wycofanie i prezentację danych źródłowych.** Dla kart użytych w dokumentach stosuj wycofanie; zweryfikuj snapshoty i nieaktywne dane w starych dokumentach. Odbiór: Testy pokrywają wybór kontaktu, brak słownika i wycofanie użytej kartoteki. Zależności: US-002, US-006, US-007, TSK-015.

**Powiązane ustalenia analizy:** CRM-02, CRM-05, FUN-15.

### US-009 — Prowadź szansę i aktywności do zamknięcia sprzedaży

**Feature:** FE-04 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako handlowiec chcę prowadzić jedną kanoniczną szansę z etapami i aktywnościami, bez obowiązku zakładania projektu.

**Zależności:** US-008.

**Kryteria odbioru:**

1. Given otwarta szansa bez projektu, When zapisano etap i aktywność, Then historia, osoba odpowiedzialna i termin są zachowane.
2. Given przegrana/anulowanie, When zamykano szansę, Then wymagany jest powód i data.
3. Given wiele ofert szansy, When jedna jest utracona, Then pozostałe i sama szansa nie są automatycznie zamykane.
4. Given lista aktywności, When wybrano Moje/Zaległe/Szczegóły, Then działa filtrowanie i właściciel bez błędnych Include.

**Taski:**

- **TSK-017 — Zastąp równoległe modele szans jednym procesem.** Dodaj listę/kartę, etap oddzielny od wyniku, kwotę/walutę, klienta, kontakt i odpowiedzialnego. Odbiór: Szansa bez projektu przechodzi poprawnie etapy i kontrolowane zamknięcie. Zależności: US-008.
- **TSK-018 — Uzupełnij cykl aktywności oraz widoki CRM.** Powiąż aktywności z szansą i klientem, dodaj planowana/w toku/zakończona/anulowana i filtry; napraw obecne błędy odczytu. Odbiór: Testy obejmują zamknięcie z powodem, kontakt obcej firmy i szczegóły aktywności. Zależności: US-008, TSK-017.

**Poza zakresem:**

- Synchronizacja e-mail/kalendarza i automatyczne kampanie; leady zależne od P09.

**Powiązane ustalenia analizy:** FUN-12, MOD-06.

### US-010 — Przygotuj i utrwal wersję oferty dla klienta

**Feature:** FE-05 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako handlowiec chcę wydać niezmienną wersję oferty i zachować historię kolejnych propozycji.

**Zależności:** US-009, US-011.

**Warunki gotowości:**

- P09: ustalić czy wydruk PDF i załączniki wchodzą do pierwszego wydania; sam snapshot wersji jest wymagany.

**Kryteria odbioru:**

1. Given nowa oferta bez numeru od użytkownika, When zapisano nagłówek, Then numer powstaje serwerowo, a walidacja nie żąda nawigacji EF.
2. Given dodanie pozycji do oferty o id innym niż 1, When zapisano towar/jednostkę, Then pozycja należy wyłącznie do właściwej oferty.
3. Given wydana wersja, When zmieniono kartotekę lub utworzono rewizję, Then poprzednia treść jest niezmienna.
4. Given dokument w stanie końcowym, When wywołano AJAX edycji, Then serwer odrzuca niedozwoloną zmianę.
5. Wydanie wersji wymaga zatwierdzonego profilu US-032; robocza edycja TSK-019 może być rozwijana wcześniej. P09 nie blokuje budowy roboczego nagłówka i pozycji.

**Taski:**

- **TSK-019 — Zbuduj poprawny nagłówek i pozycje oferty.** Użyj wejściowych VM/DTO, jawnych tras, właściwego QuotationId i ItemId/UnitId oraz jednej kalkulacji. Odbiór: Pozycje zapisują się i odczytują po odświeżeniu; brak stałej oferty 1 i endpointów w klasie zagnieżdżonej. Zależności: US-009, US-011.
- **TSK-020 — Dodaj wydawanie wersji i dziennik oferty.** Utrwal treść i status wersji, ważność, odnotowanie przekazania oraz kontrolę ponownej edycji. Odbiór: Scenariusz nowej wersji zachowuje poprzednią treść i blokuje zapis starej wersji. Zależności: US-009, US-011, TSK-019, US-032.

**Powiązane ustalenia analizy:** FUN-02, FUN-03, FUN-13, FUN-16, FUN-17.

### US-011 — Licz kwoty wspólnie dla oferty, zamówienia i dokumentu roboczego

**Feature:** FE-05 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako programista chcę wspólnego silnika kalkulacji D15 z wersjonowanym profilem. Rozwój i testy nie wymagają dostępu do Optimy; produkcyjny profil zatwierdza US-032.

**Zależności:** US-008.

**Kryteria odbioru:**

1. Given 10×100 PLN, rabat 10%, VAT 23%, When obliczono dokument, Then netto=900, VAT=207, brutto=1107.
2. Given oba rabaty, When przeliczono pozycję, Then najpierw procent, następnie kwota całej pozycji; rabat nagłówka nie jest stosowany.
3. Given rozliczenie częściami, When ostatnia część zamyka ilość, Then rabaty i reszty zaokrągleń sumują się do uzgodnionej całości.
4. Given sumy podstawione w formularzu lub nieprawidłowy rabat, When zapisano, Then serwer oblicza poprawny wynik lub odrzuca dane.
5. PLN/2 miejsca/half-up jest jawnym fixture testowym, nie zatwierdzoną regułą biznesową. Wynik wskazuje wersję profilu; wydanie dokumentów wymaga US-032.

**Taski:**

- **TSK-022 — Zaimplementuj wspólną kalkulację i rozliczenia częściowe.** Użyj jednej logiki w serwisach, spójnych decimal i snapshotów; odróżnij walutę dokumentu od raportowej. Rozwój na jawnym profilu testowym; nie zatwierdzaj P06 i nie wydawaj dokumentów na jego podstawie. Odbiór: Testy liczbowe obejmują 4+6 szt., rabat kwotowy, kody podatku i przypadki zaokrągleń. Zależności: US-008.

**Powiązane ustalenia analizy:** FUN-06.

### US-012 — Utwórz jedno zamówienie z zaakceptowanej wersji oferty

**Feature:** FE-05 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako handlowiec chcę przenieść ofertę do zamówienia z zachowaniem źródeł i bez duplikatu po ponowieniu.

**Zależności:** US-010, US-013.

**Kryteria odbioru:**

1. Given poprawna wydana wersja, When wykonano konwersję, Then powstaje jedno robocze zamówienie i źródła każdej pozycji.
2. Given ponowne kliknięcie/utrata odpowiedzi, When ponowiono konwersję tej samej wersji, Then otrzymano istniejący wynik.
3. Given inna rewizja już potwierdzonej oferty, When próbowano drugiej konwersji, Then nie można obejść reguły jednego zamówienia przez zmianę wersji.
4. Given oferta nieważna lub utracona, When wykonywana jest konwersja, Then wymagane jest dozwolone przywrócenie/nowa oferta zamiast ukrytej edycji historii.

**Taski:**

- **TSK-023 — Dodaj akcję konwersji i powiązania źródłowe.** Przenieś warunki i pozycje w atomowej operacji; obsłuż potencjalnego klienta wymagającego kwalifikacji. Odbiór: Zamówienie wskazuje konkretną wersję i pozycje źródłowe oferty. Zależności: US-010, US-013.
- **TSK-024 — Zabezpiecz jednokrotność konwersji i nawigację.** Dodaj trwały warunek jednej konwersji oferty, obsługę ponowienia i odnośniki obu kart. Odbiór: Dwie równoległe próby tworzą jeden wynik; źródłowa oferta pozostaje niezmienna. Zależności: US-010, US-013, TSK-023.

**Powiązane ustalenia analizy:** CRM-12, SAL-Q09.

### US-013 — Potwierdź zamówienie z nowym lub istniejącym projektem

**Feature:** FE-06 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako handlowiec chcę utworzyć zamówienie ręcznie i potwierdzić je z projektem tego samego klienta i spółki.

**Zależności:** US-008, US-011, US-015, US-032, US-035.

**Kryteria odbioru:**

1. Given robocze zamówienie bez projektu, When wybrano Nowy projekt i potwierdzono, Then atomowo powstaje projekt, jego powiązanie i dziennik potwierdzenia.
2. Given istniejący projekt tego samego klienta/spółki, When potwierdzono drugie zamówienie, Then dołącza do niego bez tworzenia nowego projektu.
3. Given projekt obcego klienta/spółki lub konflikt wersji, When potwierdzano, Then nie ma częściowego projektu ani potwierdzenia.
4. Given ponowienie tej samej operacji, When potwierdzenie już istnieje, Then zwracany jest poprzedni wynik.

**Taski:**

- **TSK-025 — Zbuduj poprawne zamówienie ręczne i formularz potwierdzenia.** Napraw nagłówek/pozycje i brakujące pola, zastąp demo-zapisy trwałymi operacjami, dodaj wybór/utworzenie projektu. Odbiór: Zamówienie bez oferty jest dozwolone, ale potwierdzone nie może być bez projektu. Zależności: US-008, US-011, US-015.
- **TSK-026 — Zapisz atomowe potwierdzenie i jego dziennik.** Utrwal wersję, warunki i źródła; zastosuj idempotencję oraz poprawne redirecty. Odbiór: Przechodzą OP02-A–E i przypadki dwóch zamówień w tym samym projekcie. Zależności: US-008, US-011, US-015, TSK-025, US-032.

**Powiązane ustalenia analizy:** FUN-04, FUN-05, FUN-08, FUN-17.

### US-014 — Zmieniaj potwierdzone warunki z zachowaniem historii

**Feature:** FE-06 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako kierownik sprzedaży chcę potwierdzić nową wersję zamówienia lub anulować niewykonaną resztę, bez usuwania historii realizacji.

**Zależności:** US-013, US-035.

**Kryteria odbioru:**

1. Given zmiana potwierdzonych warunków, When zatwierdzono nową wersję, Then stare potwierdzenie pozostaje niezmienne.
2. Given zaakceptowane/rozliczone ilości, When zmniejszono ilość lub zmieniono klienta/projekt, Then niedozwolona zmiana jest odrzucona.
3. Given zamówiono 10 i wykonano 4, When anulowano 6 z powodem, Then brak otwartej realizacji, ale 4 nadal wymagają rozliczenia.
4. Given czynne zlecenia przypisane do reszty, When anulowano zakres, Then wymagane jest ich wyjaśnienie zamiast automatycznego anulowania dostawcy.

**Taski:**

- **TSK-027 — Dodaj wersjonowaną zmianę warunków i anulowanie reszty.** Zastąp edytowalne statusy akcjami, zachowaj dzienniki i powód, kontroluj istniejące wykonanie. Odbiór: Brak swobodnego CRUD statusu i fizycznego usunięcia użytego zamówienia. Zależności: US-013.
- **TSK-028 — Sprawdź ograniczenia oraz agregację statusów.** Uwzględnij częściowe i anulowane ilości, odrębny stan potwierdzenia i wykonania. Odbiór: Testy odrzucają zmianę poniżej wykonania; anulowana reszta nie jest prezentowana jako wykonanie. Zależności: US-013, TSK-027.

**Powiązane ustalenia analizy:** FUN-07, FUN-09.

### US-015 — Prowadź projekt i jego dokumenty bez podwójnego liczenia

**Feature:** FE-07 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako kierownik chcę kartę projektu klienta z wieloma zamówieniami i właściwymi dokumentami realizacji.

**Zależności:** US-002, US-006, US-007.

**Kryteria odbioru:**

1. Given projekt A/K, When dołączono dokument, Then ma tę samą spółkę i zgodnego klienta tam, gdzie jest wymagany.
2. Given karta projektu, When otwarto dokumenty, Then nawigacja pokazuje rzeczywiste źródła i stany bez fikcyjnych modułów.
3. Given oferta/zamówienie/rozliczenie, When liczono mierniki, Then są osobnymi miarami i nie sumują się jako trzy przychody.
4. Given otwarte realizacje lub nieznany wynik eksportu, When zamykano projekt, Then wymagane jest wyjaśnienie lub jawny uprawniony wyjątek.

**Taski:**

- **TSK-029 — Zbuduj kartę projektu, fazy i odnośniki dokumentów.** Zachowaj układ AX z nagłówkiem, zakładkami, historią; projekt może być utworzony przez potwierdzenie zamówienia. Odbiór: Dwa zamówienia klienta są widoczne na jednym projekcie wraz z poprawnymi odnośnikami. Zależności: US-002, US-006, US-007.
- **TSK-030 — Rozdziel mierniki i kontrolę zamknięcia projektu.** Zdefiniuj prognozę/kontrakt/wykonanie/rozliczenie/eksport; koszty nieudostępnione przed P08 pokazuj jawnie. Odbiór: Raport nie miesza walut, nie sumuje etapów sprzedaży i nie nazywa szkicu przychodem księgowym. Zależności: US-002, US-006, US-007, TSK-029.

**Poza zakresem:**

- Pełna księgowość projektu i finalny rachunek kosztów przed P08.

**Powiązane ustalenia analizy:** FUN-11, OPS-03.

### US-016 — Potwierdzaj i odwracaj częściowe dostawy oraz wykonanie usług

**Feature:** FE-07 · **Priorytet:** P1 · **Wydanie:** R2 · **Start:** Planned

Jako kierownik chcę dzienniki rzeczywistej realizacji, z których wynikają ilości uprawniające do rozliczenia.

**Zależności:** US-013, US-014, US-035.

**Kryteria odbioru:**

1. Given 10 zamówionych, When zaakceptowano 4, Then pozostaje 6 i dostępne do rozliczenia 4.
2. Given dwie równoległe dostawy przekraczające resztę, When zatwierdzano, Then nadrealizacja jest odrzucona atomowo.
3. Given odwrócenie błędnej realizacji, When część ilości jest już zajęta, Then można odwrócić tylko ilość niezajętą.
4. Given zakup lub produkcja zakończona, When brak potwierdzenia dostawy/wykonania klientowi, Then dostępne do rozliczenia pozostaje 0.

**Taski:**

- **TSK-031 — Dodaj dzienniki dostaw i akceptacji usług.** Formularz pozycji pokazuje zamówione/wykonane/anulowane/pozostałe, tworzy źródła realizacji i aktualizuje agregaty. Odbiór: OP-03 działa dla towaru i usługi, z rzeczywistymi FK i bez ukrytego dokumentu faktury. Zależności: US-013, US-014.
- **TSK-032 — Dodaj odwrócenia i sprawdź równoległość ilości.** Nie edytuj utrwalonego dziennika; dodaj odwrócenie z powodem i walidacją zajętego zakresu. Odbiór: OP03-A–E i OP-05 działają na PostgreSQL bez przekroczenia zamówionej ilości. Zależności: US-013, US-014, TSK-031.

**Poza zakresem:**

- Zaawansowany WMS, wycena zapasu i formalne zwroty handlowe.

### US-017 — Przygotuj dokument roboczy z wykonanych ilości jednego zamówienia

**Feature:** FE-08 · **Priorytet:** P1 · **Wydanie:** R2 · **Start:** Planned

Jako osoba rozliczająca chcę zebrać kilka dostaw jednego zamówienia w poprawny szkic dla księgowości.

**Zależności:** US-011, US-016.

**Kryteria odbioru:**

1. Given zaakceptowane dostawy jednego zamówienia, When wybrano ilości, Then szkic zachowuje źródło każdej alokacji.
2. Given próba połączenia różnych zamówień/projektów/klientów/walut, When zapisywano, Then operacja jest odrzucona.
3. Given utworzony szkic, When sprawdzano dostępność, Then szkic nie zajmuje jeszcze ilości.
4. Given różne warunki źródłowe, When liczono kwoty, Then użyto potwierdzonych danych i serwerowej kalkulacji.

**Taski:**

- **TSK-033 — Zbuduj kartę propozycji rozliczenia i wybór realizacji.** Użyj nazwy dokument roboczy, jednej waluty i zamówienia, poprawnych referencji do dzienników. Odbiór: Kilka dostaw jednego zamówienia tworzy szkic; nie ma flagi sugerującej wystawioną fakturę. Zależności: US-011, US-016.
- **TSK-034 — Zweryfikuj źródła, ilości i podsumowania szkicu.** Sprawdź brak rezerwacji przed zatwierdzeniem, podmiany źródła i częściowe rabaty. Odbiór: Testy obejmują dwa szkice na te same realizacje i odrzucenie mieszania zamówień. Zależności: US-011, US-016, TSK-033.

**Poza zakresem:**

- Dokumenty zbiorcze z wielu zamówień, zaliczki i rozliczenie przed wykonaniem.

**Powiązane ustalenia analizy:** FUN-06, FUN-10.

### US-018 — Zatwierdź dokument i bezpiecznie zarządzaj jego zajętymi ilościami

**Feature:** FE-08 · **Priorytet:** P1 · **Wydanie:** R2 · **Start:** Planned

Jako uprawniona osoba chcę utrwalić treść i zająć ilości dokładnie raz, z kontrolowaną procedurą anulowania.

**Zależności:** US-017, US-019, US-032, US-035.

**Warunki gotowości:**

- P07: określone wymagane dane i bezpieczna procedura wyniku importu.

**Kryteria odbioru:**

1. Given dwa szkice na dostępne 4, When równolegle zatwierdzono oba po 4, Then tylko jeden zajmuje ilość.
2. Given ta sama osoba ma dwa prawa, When potwierdziła wykonanie i zatwierdza dokument, Then nie ma sztucznej blokady drugiej osoby.
3. Given zatwierdzony dokument, When zmieniono klienta/produkt, Then snapshot i sumy pozostają niezmienne.
4. Given plik mógł być przekazany lub import jest potwierdzony, When anulowano lokalnie, Then nie zwalnia się ilości bez procedury wyjaśnienia.

**Taski:**

- **TSK-035 — Zaimplementuj atomowe zatwierdzenie i snapshot.** Utrwal dane stron, ceny i podatki, uprawnienie, wersję, numer i alokacje w jednej operacji. Odbiór: OP07-A–E przechodzą; formularz nie może ustawić IsPosted/IsExported zamiast operacji. Zależności: US-017, US-019.
- **TSK-036 — Dodaj anulowanie/zastąpienie zależne od przekazania.** Zachowaj historię i numer, unieważniaj nieudostępnione paczki spójnie, blokuj nieznany wynik importu. Odbiór: Macierz OP-10 zapobiega zwolnieniu i ponownemu rozliczeniu już przekazanych ilości. Zależności: US-017, US-019, TSK-035.

**Powiązane ustalenia analizy:** FUN-09, DAT-02, SEC-06.

### US-019 — Zweryfikuj kontrakt importu dokumentów roboczych do Optimy

**Feature:** FE-09 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Ready

Jako właściciel integracji chcę dowodu rzeczywistego importu w Optimie przed utrwaleniem formatu i profilu kalkulacji.

**Zależności:** brak.

**Kryteria odbioru:**

1. Given używana wersja i moduły Optimy, When uzgodniono import z operatorem, Then zapisano format, miejsce, bufor/ostateczny dokument i odpowiedzialność numeracji.
2. Given uprawniona specyfikacja/próbki, When wykonano import w oddzielnej firmie testowej, Then porównano klienta, pozycje, rabaty, VAT i sumy.
3. Given ponowny import tego samego pliku i błąd mapowania, When wykonano próbę, Then opisano wykrywanie duplikatów i postępowanie.
4. Given brak dostępu lub dokumentacji, When zakończono rozpoznanie, Then zapisano konkretny brak i właściciela; story nie jest oznaczone Done bez wymaganego dowodu.

**Taski:**

- **TSK-037 — Zbierz wersję, moduły, specyfikację i zasady odbioru.** Ustal z właścicielem systemu wymagania P06/P07, źródło legalnej specyfikacji i sposób potwierdzania wyniku. Odbiór: Powstaje wersjonowany kontrakt i jawna lista braków bez wymyślania własnego XML. Zależności: brak.
- **TSK-038 — Wykonaj próbę importu i zapisz dowody oraz profile.** Na firmie testowej Optimy porównaj pozycje, kwoty, format, dwa podmioty i ponowienie; zatwierdź profile. Odbiór: Próba importu ma wynik od operatora; blokady dostępu pozostają jawne, a test nie dotyka firmy produkcyjnej. Zależności: TSK-037.

**Poza zakresem:**

- Implementacja KSeF, bezpośredni zapis do bazy Optimy, deklaracja wsparcia niezweryfikowanych wersji.

### US-020 — Generuj niezmienne paczki eksportu i bezpieczne ponowienia

**Feature:** FE-09 · **Priorytet:** P1 · **Wydanie:** R2 · **Start:** Planned

Jako operator chcę wyeksportować zatwierdzone dokumenty spółki w formacie potwierdzonym dla Optimy.

**Zależności:** US-018, US-019, US-032, US-035.

**Kryteria odbioru:**

1. Given dokumenty jednej spółki i profil, When wygenerowano paczkę, Then manifest i wersje są utrwalone przed pobraniem.
2. Given ponowne pobranie, When paczka istnieje, Then zwrócono tę samą treść i identyfikatory, bez nowego dokumentu.
3. Given rozpoczęte lub przerwane wydawanie pliku, When oceniono stan, Then nie przyjmuje się automatycznie braku przekazania.
4. Given błąd generowania lub inna spółka, When pobierano paczkę, Then nie jest wydany niepełny/obcy plik.

**Taski:**

- **TSK-039 — Zbuduj adapter profilu, paczki i manifest.** Oddziel kontrakt wewnętrzny od formatu XML, utrwal powiązania i sumy kontrolne; nie czytaj zmiennych danych zamiast snapshotu. Odbiór: Paczka spełnia zweryfikowany kontrakt z US-019 i zachowuje stałą treść. Zależności: US-018, US-019.
- **TSK-040 — Zabezpiecz wydawanie plików i wznowienie.** Zapisz możliwe udostępnienie przed wydaniem pliku, kontroluj prawa spółki i unikaj wielu czynnych eksportów tego samego dokumentu. Odbiór: OP-08 obejmuje przerwanie, ponowienie, błąd generowania oraz odmowę obcego pobrania. Zależności: US-018, US-019, TSK-039.

### US-021 — Uzgadniaj wynik importu osobno dla każdego dokumentu

**Feature:** FE-09 · **Priorytet:** P1 · **Wydanie:** R2 · **Start:** Planned

Jako operator chcę rozróżniać plik pobrany, dokument przyjęty, odrzucony i wynik nieznany, z referencją z Optimy.

**Zależności:** US-020, US-035.

**Kryteria odbioru:**

1. Given częściowy import paczki, When zapisano wynik, Then przyjęte i odrzucone dokumenty mają odrębne stany.
2. Given import do bufora, When potwierdzono odbiór, Then nie ustawia się informacji o wystawieniu/zaksięgowaniu faktury.
3. Given wynik nieznany, When ponowiono proces, Then zachowano tożsamość dokumentu i nie utworzono niezależnego rozliczenia.
4. Given ręczne potwierdzenie, When zapisano wynik, Then zachowano autora, dowód, czas i historię zmian.

**Taski:**

- **TSK-041 — Dodaj panel wyników i referencje zewnętrzne.** Zaimplementuj OP-09, ręczne audytowane potwierdzenie jako wariant MVP oraz listę wymagających wyjaśnienia. Odbiór: Można potwierdzić konkretne dokumenty, nie przypisując automatycznie sukcesu całej paczce. Zależności: US-020.
- **TSK-042 — Zweryfikuj częściowy import i procedurę błędów.** Sprawdź dowody, odrzucenie, cofnięcie błędnego potwierdzenia i ochronę przed nową fakturą zastępczą bez uzgodnienia. Odbiór: Scenariusze AC13–15/17 oraz OP-10 mają kontrolowany wynik. Zależności: US-020, TSK-041.

### US-022 — Twórz zamówienia zakupu projektu z jawnym zapotrzebowaniem

**Feature:** FE-10 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako kupiec chcę kupić towary lub usługi do projektu i zachować pozycję źródłową oraz potwierdzone warunki.

**Zależności:** US-013, US-014.

**Kryteria odbioru:**

1. Given projekt i zapotrzebowanie, When utworzono zakup, Then nagłówek i pozycje mają jawne FK, jednostki i źródła.
2. Given inne spółki/projekty, When mieszano pozycje, Then zapis jest odrzucony.
3. Given potwierdzenie zakupu, When zmieniono później warunki, Then poprzedni dziennik pozostaje niezmienny.
4. Given zakres już zlecony, When ponownie zamawiano, Then system pokazuje istniejące przypisania i kontroluje nadmierne zlecenie.

**Taski:**

- **TSK-043 — Dodaj pozycje zakupowe i powiązania zapotrzebowania.** Zastąp ręczne techniczne pola relacjami i decimal, obsłuż jednego dostawcę i projekt dokumentu. Odbiór: Zakup pokazuje źródło i właściwe ilości, bez martwych identyfikatorów. Zależności: US-013, US-014.
- **TSK-044 — Dodaj potwierdzenie i kontrolę zmian zakupu.** Zapisz dziennik warunków, wersję i anulowanie wyłącznie niewykonanej części. Odbiór: Testy obejmują obce relacje, ponowienie utworzenia i ochronę potwierdzonej historii. Zależności: US-013, US-014, TSK-043.

**Poza zakresem:**

- Zakupy zbiorcze wielu projektów, intercompany i księgowanie faktur zakupu.

**Powiązane ustalenia analizy:** DAT-05.

### US-023 — Rejestruj częściowe przyjęcia zakupów bez podwójnego wykonania sprzedaży

**Feature:** FE-10 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako operator chcę przyjmować część dostawy/usługi do projektu i znać otwartą resztę.

**Zależności:** US-022, US-016.

**Warunki gotowości:**

- P08: uzgodniona wycena operacyjna przyjęć przed raportowaniem kosztów.

**Kryteria odbioru:**

1. Given zakup 10, When przyjęto 4, Then pozostało 6, z dziennikiem odbioru.
2. Given przyjęcie do projektu, When sprawdzono sprzedaż, Then nie powstała automatyczna dostawa klientowi.
3. Given błąd przyjęcia lub nadprzyjęcie, When odwracano/ponawiano, Then historia i ilości pozostają spójne.
4. Given koszt operacyjny, When prezentowano go w projekcie, Then jest odróżniony od zobowiązania i kosztu księgowego.

**Taski:**

- **TSK-045 — Dodaj dziennik przyjęć i akceptacji usług zakupowych.** Zaimplementuj częściowe ilości, źródła i kontrolowane odwrócenia, bez przepisywania stanu sprzedaży. Odbiór: Przyjęcie nie tworzy dokumentu rozliczeniowego klienta. Zależności: US-022, US-016.
- **TSK-046 — Uzgodnij i pokaż miary zakupów projektu.** Domknij część P08 dla zobowiązań/przyjęć i zasad wyceny operacyjnej; zweryfikuj bez podwójnego liczenia. Odbiór: Projekt rozróżnia otwarty zakup, przyjęcie i rozliczenie; brak fałszywej marży. Zależności: US-022, US-016, TSK-045.

### US-024 — Zaplanuj produkcję wyrobu w projekcie

**Feature:** FE-11 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako planista chcę zlecenie produkcyjne z operacjami, komponentami i źródłem zapotrzebowania.

**Zależności:** US-013, US-014, US-035.

**Kryteria odbioru:**

1. Given wyrób i projekt, When utworzono zlecenie, Then ilość, jednostka, źródło sprzedaży i plan operacji mają jawne relacje.
2. Given prosta BOM/marszruta, When skopiowano ją do zlecenia, Then późniejsze zmiany wzorca nie zmieniają planu historycznego.
3. Given komponenty inne niż wyrób, When liczono zapotrzebowanie, Then stosowano ilości komponentów, nie limit 1:1 sprzedaży.
4. Given zlecenie niezwolnione lub obca spółka, When próbowano wykonania, Then operacja jest odrzucona.

**Taski:**

- **TSK-047 — Dodaj nagłówek, plan operacji i komponenty.** Ujednolić ProdOrderId/RecId i FK, użyj snapshotu prostego planu i kontekstu projektu. Odbiór: Zlecenie i pozycje mają spójne źródła i jednostki bez stringowych sierot. Zależności: US-013, US-014.
- **TSK-048 — Dodaj zwolnienie do produkcji i kontrolę przypisań.** Wprowadź jawne przejścia utworzone/zaplanowane/zwolnione i informację o już zleconych ilościach. Odbiór: Testy obejmują kopiowanie planu, niewłaściwą spółkę i niedozwolone raportowanie. Zależności: US-013, US-014, TSK-047.

**Poza zakresem:**

- Pełne MRP, planowanie skończonych zdolności i księgowy WIP.

### US-025 — Raportuj wykonanie produkcji i braki

**Feature:** FE-11 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako kierownik produkcji chcę zatwierdzić ilości dobre i braki bez oznaczania ich jako dostarczonych klientowi.

**Zależności:** US-024, US-016, US-035.

**Warunki gotowości:**

- P08: model kosztów przed udostępnieniem wyceny produkcji.

**Kryteria odbioru:**

1. Given zakończono operację, When sprawdzono zlecenie, Then nie uznano automatycznie całego wyrobu za gotowy.
2. Given raport ilości dobrej i braków, When zatwierdzono, Then zachowano autora, datę i historię.
3. Given zakończona produkcja bez potwierdzenia dostawy, When tworzono dokument roboczy, Then brak uprawnionej ilości sprzedaży.
4. Given nadwyżka lub odwrócenie, When zmieniano wykonanie, Then wymagane jest uprawnienie i spójna historia.

**Taski:**

- **TSK-049 — Dodaj dzienniki wykonania operacji i zlecenia.** Raportuj wynik dobry/braki oraz kontrolowane zgłoszenie zakończenia i zamknięcie. Odbiór: Operacje i wynik wyrobu są osobnymi etapami bez automatycznej sprzedaży. Zależności: US-024, US-016.
- **TSK-050 — Sprawdź ilości, korekty operacyjne i koszty.** Uzgodnij P08 dla kosztu produkcji; blokuj fałszywe podwójne ujęcie komponentu i wyrobu w raporcie. Odbiór: Testy obejmują częściowe wykonanie, braki i brak dostawy; koszt nie jest deklarowany bez uzgodnionej metody. Zależności: US-024, US-016, TSK-049.

### US-026 — Zlecaj samodzielną pracę lub zadanie do operacji produkcji

**Feature:** FE-12 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako kierownik chcę osobne zlecenie pracy projektu z zakresem, terminem i odpowiedzialnym.

**Zależności:** US-013, US-014, US-035.

**Kryteria odbioru:**

1. Given projekt bez produkcji, When utworzono samodzielne zlecenie pracy, Then zadanie można zwolnić do wykonania.
2. Given źródło produkcyjne lub sprzedażowe, When powiązano zadanie, Then należą do właściwej spółki i projektu.
3. Given wstrzymanie/anulowanie, When próbowano nowego wykonania, Then obowiązują dozwolone stany i powód.
4. Given otwarte karty, When zamykano zadanie, Then nie są pomijane bez jawnego rozstrzygnięcia.

**Taski:**

- **TSK-051 — Dodaj odrębny model i kartę zlecenia pracy.** Nie utożsamiaj zlecenia z WorkCard; zapisz zakres, plan czasu, zespół i opcjonalne źródło. Odbiór: Samodzielne zadanie jest możliwe bez sztucznego ProdOrder. Zależności: US-013, US-014.
- **TSK-052 — Dodaj zwolnienie, wstrzymanie i zamknięcie.** Egzekwuj przejścia i spójność projektu, przygotuj odczyt otwartych kart wykonania. Odbiór: OP-11 działa dla pracy samodzielnej i źródła produkcyjnego. Zależności: US-013, US-014, TSK-051.

### US-027 — Przekazuj i akceptuj karty wykonania pracy

**Feature:** FE-12 · **Priorytet:** P1 · **Wydanie:** R3 · **Start:** Planned

Jako wykonawca chcę przekazać faktycznie wykonaną pracę, a jako kierownik zaakceptować ją lub odrzucić z powodem.

**Zależności:** US-026, US-035.

**Warunki gotowości:**

- P08: minimalny sposób rejestracji czasu i ewentualna wycena.

**Kryteria odbioru:**

1. Given dwie zaakceptowane karty 2h i 3h jednego zlecenia, When agregowano, Then wykonanie wynosi 5h liczone raz.
2. Given karta przekazana, When zwykły użytkownik edytuje, Then musi wrócić przez kontrolowaną ścieżkę.
3. Given odrzucenie lub poprawka zaakceptowanej karty, When zapisano, Then istnieje powód/historia, a oryginał nie znika.
4. Given karta usługi, When ją zaakceptowano, Then nie tworzy automatycznie wykonania sprzedaży ani dokumentu roboczego.

**Taski:**

- **TSK-053 — Dodaj kartę, przekazanie i akceptację wykonania.** Rozdziel wykonawcę i autora, przyjmuj jawny czas trwania oraz ilość i wynik; ustal minimalny tryb P08. Odbiór: Karta ma cykl robocza/przekazana/zaakceptowana/odrzucona i właściwe uprawnienia. Zależności: US-026.
- **TSK-054 — Dodaj odwrócenie i kontrolę agregacji.** Zachowaj historię korekty, nie licz pracy dwa razy w produkcji i projekcie; koszt dopiero po uzgodnieniu stawek. Odbiór: OP11-A–E przechodzą bez podwójnych godzin i fałszywej sprzedaży. Zależności: US-026, TSK-053.

### US-028 — Uruchamiaj środowisko Windows i macOS ARM64 według jednej instrukcji

**Feature:** FE-13 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako programista chcę odtworzyć aplikację, PostgreSQL i dane dwóch spółek po sklonowaniu repozytorium.

**Zależności:** US-003, US-004.

**Kryteria odbioru:**

1. Given checkout i zadeklarowane narzędzia, When wykonano instrukcję, Then działają baza, migracje i dane startowe.
2. Given Windows oraz Apple Silicon, When dobierano obrazy, Then brak stałego wymuszenia niewłaściwej architektury i zależności LocalDB/IIS.
3. Given sekrety lokalne, When sprawdzono Git, Then nie ma poświadczeń ani danych produkcyjnych w śledzonych plikach.
4. Given reset bazy deweloperskiej, When operator go wybiera, Then zakres jest jawny i nie dotyka przypadkowego środowiska.

**Taski:**

- **TSK-055 — Dodaj Docker Compose PostgreSQL i przenośne uruchomienie.** Przygotuj przykładową konfigurację bez sekretów, dotnet CLI i dane startowe dwóch spółek. Odbiór: Świeże środowisko odtwarza bazę bez MSSQL i konsoli Visual Studio. Zależności: US-003, US-004.
- **TSK-056 — Sprawdź architektury i przygotuj przekazanie na Maca.** Udokumentuj ARM64/AMD64, certyfikaty developerskie, sekrety i logiczny backup; wskaż co faktycznie przetestowano na każdym systemie. Odbiór: Instrukcja nie deklaruje testu na Macu bez dowodu z Maca; Windows ma odtwarzalny wynik. Zależności: US-003, US-004, TSK-055.

**Poza zakresem:**

- Publikacja na produkcji i kopiowanie katalogu danych PostgreSQL między systemami.

**Powiązane ustalenia analizy:** OPS-07.

### US-029 — Wymagaj builda, testów i review przed scaleniem prac Claude Code

**Feature:** FE-13 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako reviewer chcę PR powiązany ze story i dowodami kryteriów odbioru oraz automatyczne sprawdzenia na Linuxie.

**Zależności:** US-001, US-003, US-004, US-033.

**Kryteria odbioru:**

1. Given PR, When wykonano CI, Then przechodzą build i wymagane testy na PostgreSQL oraz nie ujawniają sekretów.
2. Given zmiana schematu, When review ocenia PR, Then dostępne są migracja, skrypt i wynik odtworzenia.
3. Given implementacja story, When autor zgłasza odbiór, Then PR wskazuje zgłoszenie i dowody konkretnych kryteriów.
4. Given nieprzechodzący wymagany check, When próbowano merge zgodnie z regułami repozytorium, Then nie jest zwykłą ścieżką akceptacji.

**Taski:**

- **TSK-057 — Dodaj pipeline Linux i sensowne testy integracyjne.** Rozszerz minimalny workflow US-033 o rzeczywisty PostgreSQL, migracje i testy integracyjne, bez powielania niezależnego pipeline. Odbiór: Workflow jest powtarzalny i nie zależy od lokalnej bazy użytkownika. Zależności: US-001, US-003, US-004, US-033.
- **TSK-058 — Dodaj szablon PR i instrukcję pracy Claude Code.** Zdefiniuj mały PR, zakres story, walidację, code/peer review i brak samodzielnych decyzji księgowych; skonfiguruj wymagane checki po ich pierwszym poprawnym uruchomieniu. Odbiór: Reviewer ma kompletny kontrakt odbioru, a wymagane checki odpowiadają rzeczywistym workflow. Zależności: US-001, US-003, US-004, TSK-057.

**Powiązane ustalenia analizy:** OPS-02.

### US-030 — Odbierz produkcyjne wdrożenie aplikacji Docker na OVH

**Feature:** FE-14 · **Priorytet:** P1 · **Wydanie:** R4 · **Start:** Planned

Jako operator chcę kontrolowanego wdrożenia z prywatną bazą i planem powrotu zgodnym z migracją danych.

**Zależności:** US-021, US-028, US-029, US-034, US-031.

**Warunki gotowości:**

- Dane środowiska OVH: dostęp, domena, zasoby i sposób przechowywania sekretów.

**Kryteria odbioru:**

1. Given przygotowany VPS i domena, When wdrożono, Then publiczny jest reverse proxy TLS, a PostgreSQL pozostaje w sieci prywatnej.
2. Given nowa wersja, When wykonywano migrację, Then uruchamia ją kontrolowany etap z właściwymi uprawnieniami, nie każda instancja aplikacji.
3. Given restart/aktualizacja, When odtworzono kontenery, Then dane bazy i klucze Data Protection pozostają trwałe.
4. Given błąd wdrożenia, When wykonywano powrót, Then plan uwzględnia zgodność schematu i nowe zapisy, nie tylko poprzedni obraz.

**Taski:**

- **TSK-060 — Dodaj kontrolowany pipeline wdrożeniowy i runbook.** Oddziel użytkownika migracji od aplikacji, zdefiniuj bramkę produkcyjną i scenariusz powrotu. Odbiór: Dowód wdrożenia staging i przećwiczony plan powrotu; produkcja nie jest dorozumianym skutkiem merge. Zależności: US-021, US-028, US-029, US-034, US-031.

### US-031 — Odtwarzaj bazę i obserwuj pracę ERP

**Feature:** FE-14 · **Priorytet:** P1 · **Wydanie:** R4 · **Start:** Planned

Jako operator chcę wykryć awarię oraz odtworzyć dane i pliki w uzgodnionym czasie.

**Zależności:** US-034.

**Warunki gotowości:**

- Uzgodnione RPO/RTO i budżet retencji.

**Kryteria odbioru:**

1. Given uzgodnione RPO/RTO, When skonfigurowano backup, Then kopia jest poza VPS i obejmuje wymagane dane/pliki.
2. Given nowa odizolowana instancja, When wykonano restore, Then można uruchomić aplikację i sprawdzić spójność dokumentów.
3. Given brak miejsca, błąd backupu lub niedostępność, When przekroczono warunek, Then powstaje sprawdzony alert.
4. Given logi, When analizowano błąd, Then jest korelacja operacji bez haseł i tokenów.

**Taski:**

- **TSK-061 — Uzgodnij RPO/RTO i wdroż backup poza VPS.** Dobierz harmonogram/WAL/retencję do celu, szyfrowanie i zakres obejmujący bazę oraz załączniki. Odbiór: Parametry i odpowiedzialny operator są zapisane; nie obiecuje się HA pojedynczego VPS. Zależności: US-034.
- **TSK-062 — Przećwicz restore i monitorowanie.** Odtwórz kopię na izolacji, sprawdź logowanie i próbkę procesu, skonfiguruj logi stdout, zdrowie/miejsce oraz alert backupu. Odbiór: Istnieje datowany dowód restore oraz sprawdzenia alertów, zgodny z RPO/RTO. Zależności: US-034, TSK-061.

### US-032 — Zatwierdź produkcyjny profil walut i zaokrągleń P06

**Feature:** FE-05 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako właściciel procesu zatwierdzam wersjonowany profil finansowy na podstawie prób Optimy; profil testowy nie uprawnia do wydania dokumentów.

**Zależności:** US-008, US-019.

**Kryteria odbioru:**

1. Profil określa waluty, kursy, precyzję, kody podatku, miejsca zaokrągleń i podział reszt; przykłady i wynik odbiorcy są zapisane bez domysłów.
2. Zatwierdzenie ma wersję i wskazanego akceptującego; istniejące snapshoty zachowują poprzedni profil.
3. Serwer odrzuca wydanie wersji oferty, potwierdzenie zamówienia, zatwierdzenie rozliczenia i eksport z profilem niezatwierdzonym.

**Taski:**

- **TSK-021 — Uzgodnij profil walut, podatków i zaokrągleń z przykładami.** Domknij P06 na podstawie wyniku próby Optimy; zapisz reguły kodów podatku, precyzji i podziału reszty. Odbiór: Wersjonowany profil i zestaw przykładów mają potwierdzony wynik odbiorcy. Zależności: US-008, US-019.

### US-033 — Uruchom minimalne CI przed migracją PostgreSQL

**Feature:** FE-13 · **Priorytet:** P0 · **Wydanie:** R0 · **Start:** Ready

Jako reviewer chcę automatycznego restore/build i testów izolowanych od biznesowej bazy już dla pierwszych PR.

**Zależności:** brak.

**Kryteria odbioru:**

1. Linux CI działa na czystym checkout: restore/build rozwiązania i istniejące testy HTTP/jednostkowe bez bazy użytkownika.
2. Jeżeli projektów testowych jeszcze nie ma, workflow jawnie odnotowuje brak testów; nie raportuje go jako wykonanych testów.
3. Wersja SDK odpowiada repozytorium i zostanie podniesiona w US-003; wymagany stabilny status jest ustawiany dopiero po rzeczywistym sukcesie workflow.

**Taski:**

- **TSK-064 — Dodaj minimalny workflow restore, build i testów bez biznesowej bazy.** Dodaj GitHub Actions dla PR oraz master; bez sekretów bazy użytkownika i bez tworzenia fałszywego wymaganego statusu przed pierwszym uruchomieniem. Odbiór: PR zawiera rzeczywisty wynik workflow oraz jawny zakres wykonanych testów; brak zależności od US-004. Zależności: brak.

### US-034 — Udostępnij wcześniejszy staging z danymi testowymi

**Feature:** FE-14 · **Priorytet:** P1 · **Wydanie:** R1 · **Start:** Planned

Jako właściciel procesu chcę środowiska akceptacyjnego niezależnego od dostępności importu Optimy; nie oznacza ono zgody na produkcję.

**Zależności:** US-028, US-033.

**Warunki gotowości:**

- Właściciel dostarcza środowisko/domenę i konfigurację dostępów poza publicznym repozytorium.

**Kryteria odbioru:**

1. Wdrożenie wskazuje commit/obraz, prywatny PostgreSQL, TLS, kontrolę dostępu i konfigurację zewnętrzną; staging nie zależy od US-021.
2. Restart zachowuje bazę i klucze Data Protection, migracje są kontrolowanym etapem, a instrukcja pozwala odtworzyć środowisko.
3. Pierwszy staging używa danych testowych; backup/restore jest odebrany przed przyjęciem rzeczywistych danych. Dostępów VPS nie konfiguruje się w TSK-001.

**Taski:**

- **TSK-059 — Przygotuj obrazy i konfigurację staging/OVH.** Dodaj wieloetapowy Dockerfile i Compose, przypięte obrazy, sekrety zewnętrzne, proxy, trwałe wolumeny i health checks. Odbiór: Próba staging potwierdza TLS, prywatną bazę i trwałość po restarcie. Zależności: US-028, US-033.

### US-035 — Administruj prawami operacji w spółce

**Feature:** FE-03 · **Priorytet:** P1 · **Wydanie:** R0 · **Start:** Planned

Jako administrator uprawnień chcę jawnie nadawać i odbierać prawa operacji w konkretnej spółce oraz widzieć historię przydziałów.

**Zależności:** US-005.

**Warunki gotowości:**

- Przed konfiguracją produkcyjnych ról uzgodnij przydziały z właścicielem procesu; model i testy używają jawnych ról testowych.

**Kryteria odbioru:**

1. Istnieją lista praw operacji, macierz rola–prawo oraz ekran nadawania/odbierania przydziałów użytkownikom w spółce; zmiany są audytowane.
2. Domyślnie brak prawa oznacza odmowę na serwerze. Odebranie członkostwa/prawa działa przy kolejnej operacji; cache i zadania nie omijają kontroli.
3. Testy wykazują brak dostępu do obcej spółki, brak eskalacji przez formularz i rozdzielenie SalesFulfillment.Confirm od SalesProposal.Approve.
4. Przykładowi właściciele w specyfikacji nie są automatycznymi przydziałami biznesowymi. Admin nie omija stanów dokumentów ani ilości.

**Taski:**

- **TSK-065 — Zbuduj model praw spółki i administrację przydziałami.** Zaimplementuj prawa, role, przydziały, polityki operacji i ekran administracji z historią zmian. Odbiór: Każdy przydział ma zakres spółki; kontrola praw działa na serwerze, nie tylko przez menu. Zależności: US-005.
- **TSK-066 — Zweryfikuj nadawanie, odbieranie i izolację praw.** Dodaj testy macierzy praw, odebrania uprawnień i prób eskalacji między spółkami. Odbiór: Rzeczywisty PostgreSQL potwierdza izolację przydziałów; testy HTTP odrzucają podmieniony kontekst i brak prawa operacji. Zależności: TSK-065.

### US-036 — Uporządkuj nieużywane zasoby statyczne i zgodność Bootstrap

**Feature:** FE-13 · **Priorytet:** P2 · **Wydanie:** R1 · **Start:** Planned

Jako opiekun aplikacji chcę usunąć zbędne publiczne zasoby UI po sprawdzeniu ich rzeczywistego użycia.

**Zależności:** brak.

**Kryteria odbioru:**

1. Inwentaryzacja obejmuje wwwroot/_old, wersje Bootstrap/jQuery i referencje z layoutów, widoków oraz dynamicznych URL.
2. Usunięto tylko potwierdzone nieużywane pliki; reprezentatywne formularze, modale i AJAX działają bez błędów konsoli.
3. PR nie wykonuje nieuzgodnionej przebudowy całego interfejsu; stałe liczniki wiadomości są jawnie usunięte z widoku albo oznaczone jako demo bez sugerowania prawdziwych danych.

**Taski:**

- **TSK-067 — Sprawdź referencje i wycofaj nieużywane publiczne biblioteki UI.** Udokumentuj użycie wwwroot/_old i Bootstrap 4/5, następnie usuń potwierdzone zbędne zasoby w osobnym PR. Odbiór: Dowody obejmują inwentaryzację i sprawdzenie reprezentatywnych ekranów po zmianie; brak masowej migracji UI w PR bezpieczeństwa. Zależności: brak.

## Publikacja i utrzymanie

Specyfikacje: [procesy](../analiza/04-procesy-docelowe-AX2012.md), [operacje](../analiza/05-specyfikacja-operacji-sprzedazy-i-projektu.md), [audyt](../analiza/03-audyt-kodu.md).

Skrypt [Sync-GitHubBacklog.ps1](Sync-GitHubBacklog.ps1) waliduje strukturę i publikuje elementy na podstawie trwałych znaczników. Ponowienie odnajduje istniejące zgłoszenia zamiast duplikowania. Nie zamyka istniejących zgłoszeń i nie nadpisuje niepowiązanych elementów.

Stan pracy i dyskusja po publikacji są prowadzone w GitHub. JSON jest wersjonowaną bazą zakresu, nie równoległą tablicą statusów. Zmiany zakresu należy uzgadniać i aktualizować w specyfikacjach oraz zgłoszeniach. Ponowienie publikatora nie resetuje stanu wykonania elementów obecnych w Projects.

Projects: typ pracy, priorytet, wydanie i gotowość pozwalają filtrować backlog. Relacje sub-issues są właściwą hierarchią; etykieta jej nie zastępuje. Publikacja Issues i Projects mają odrębne wyniki/uprawnienia; rejestr publikacji pokazuje faktyczny rezultat.

