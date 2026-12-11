# Gr8B — analiza wstępna i plan pracy dla Claude Code

Data: 11 grudnia 2026. Status: analiza kodu, propozycje do doprecyzowania biznesowego.

Aktualizacja z 12 grudnia 2026: zakończono kolejny przegląd statyczny i przygotowano [mapę istniejących procesów](02-mapa-procesow-stan-obecny.md) oraz [audyt kodu z dowodami i wynikiem builda](03-audyt-kodu.md). Build do osobnego katalogu zakończył się pomyślnie; wcześniejsza blokada DLL opisana poniżej jest wynikiem poprzedniej próby. Nowe dokumenty uszczegóławiają stan obecny; nie stanowią potwierdzenia działania aplikacji na bazie.

## Uzgodnienia po analizie — obowiązujące

Etap 3: użytkownik zaakceptował jedną konwersję wersji oferty do zamówienia, zamówienia ręczne, dokument roboczy z jednego zamówienia, kolejność rabatów netto i brak obowiązkowej drugiej osoby. Konkretny zakres prac: [backlog realizacji](../backlog/README.md), dane publikacji [backlog.json](../backlog/backlog.json), pierwsza praca [Claude Code](../backlog/CLAUDE-FIRST-TASK.md). D01–D16 w dokumencie 04 są wiążącym rejestrem; wcześniejsze pytania/alternatywy poniżej są materiałem historycznym.

Doprecyzowania procesowe z 12 grudnia 2026: projekt obowiązkowy od potwierdzenia zamówienia, możliwość wielu zamówień w projekcie tego samego klienta i spółki, towary/usługi/produkcja na zamówienie, częściowa realizacja i rozliczenie tylko zaakceptowanych dostaw/wykonań, osobne zlecenia pracy i karty wykonania. Zaliczki poza pierwszą wersją. Pierwszy odbiorca eksportu: Comarch ERP Optima. Rejestr decyzji i propozycje szczegółowe: [04-procesy-docelowe-AX2012.md](04-procesy-docelowe-AX2012.md).

Poniższe decyzje użytkownika zastępują warianty i pytania w dalszej części pierwotnej analizy:

- Start z pustej bazy PostgreSQL. Transfer danych z MSSQL, ETL i cutover danych historycznych nie wchodzą do backlogu. Historia MSSQL pozostaje materiałem referencyjnym; nowa baza otrzymuje własne migracje i kontrolowane dane startowe.
- Wiele spółek z oddzielnymi danymi i numeracją od pierwszej wersji. Nie odkładać izolacji danych na późniejszy etap.
- Dokumenty fakturowe są robocze i przekazywane eksportem do księgowości. KSeF jest poza zakresem całego projektu. Należy odróżnić numer dokumentu ERP od numeru faktury nadanego w księgowości; szczegóły tego podziału wymagają kontraktu eksportu.
- Użytkownik dopuszcza wybór narzędzia backlogu; GitHub jest rekomendacją, a nie zatwierdzonym przez niego wyborem.

### Rekomendacja narzędzia

Rekomendowany zestaw: istniejące repozytorium GitHub, GitHub Issues + Projects dla backlogu oraz GitHub Actions dla CI/CD. Epic → Feature → User Story → Task odwzorować przez rzeczywiste relacje rodzic–dziecko między issues; etykieta typu lub pole klasyfikujące uzupełnia relację, nie zastępuje jej. Szablony zgłoszeń i specyfikacje w repozytorium mają umożliwić jednoznaczne przekazywanie pracy Claude Code.

| Wariant | Dopasowanie | Koszt organizacyjny / ograniczenie |
|---|---|---|
| GitHub Issues + Projects | Wspólne miejsce kodu, PR, dyskusji i backlogu; zagnieżdżone sub-issues | Trzeba ustalić własne typy pracy i widoki; sprawdzić dostępność ustawień dla konta osobistego lub organizacji |
| GitHub + Azure Boards | Najbardziej bezpośrednie dopasowanie do natywnej hierarchii Epic/Feature/User Story/Task | Dwa systemy i integracja; dobry wybór przy rozbudowanym planowaniu portfela i procesach zespołowych |
| GitLab | Jedna platforma kodu i planowania | Przeniesienie repozytorium; epiki wymagają Premium/Ultimate, a szczegóły hierarchii zależą od planu |

GitHub obsługuje do ośmiu poziomów sub-issues, więc wymagane cztery poziomy można odwzorować. Azure Boards pozostaje alternatywą, jeśli natywny model planowania okaże się ważniejszy od wspólnego miejsca pracy. Nie zakłada się żadnej zależności hostingu OVH od wyboru narzędzia backlogu.

Źródła: [GitHub sub-issues](https://docs.github.com/en/issues/tracking-your-work-with-issues/using-issues/adding-sub-issues), [Azure Boards — hierarchia](https://learn.microsoft.com/en-us/azure/devops/boards/backlogs/define-features-epics), [GitLab — epiki i plany](https://docs.gitlab.com/user/group/epics/). Nie konfigurowano usług zewnętrznych.

### Fundament wielu spółek — wymagania dla Claude Code

Proponowana architektura danych: wspólna baza i schemat z obowiązkowym DataAreaId w tabelach należących do spółki, zgodnie z konwencją AX. Jest to izolacja logiczna; wybór osobnych baz będzie potrzebny, jeśli wymagania odbiorców obejmą izolację fizyczną.

1. Zdefiniować CompanyInfo/DataArea oraz członkostwo użytkownika w spółce i uprawnienia w obrębie spółki. Konto Identity jest globalne; dostęp do spółek jest jawny.
2. Aktywna spółka wynika z wyboru zweryfikowanego po stronie serwera. DataAreaId z formularza lub nagłówka nie jest dowodem uprawnienia. Brak kontekstu ma blokować operację, bez domyślnej spółki zastępczej.
3. Dokumenty CRM, sprzedaży, projektów, zakupów, produkcji i pracy są spółkowe. Współdzielenie klientów, kontaktów i słowników wymaga jawnej decyzji; domyślnie dane biznesowe pozostają oddzielne. Dostęp do danych wielu spółek wymaga osobnego uprawnienia.
4. Odczyty ograniczyć filtrem kontekstu spółki; przy zapisie walidować przynależność encji i wszystkich powiązań. Filtr zapytań nie stanowi kompletnej ochrony, szczególnie dla SQL bezpośredniego i operacji administracyjnych.
5. Dla relacji spółkowych stosować klucze alternatywne (DataAreaId, RecId) i odpowiadające im złożone FK. RecId może pozostać globalnym kluczem technicznym. Baza ma odrzucać dokument spółki A wskazujący projekt lub klienta spółki B.
6. Numeracja i jej unikalne ograniczenia obejmują spółkę, kod sekwencji i uzgodniony okres. Generowanie numerów musi być bezpieczne przy współbieżności; nie zakładać numeracji bez luk bez osobnego wymagania.
7. Cache, eksporty, zadania w tle, pliki i audyt zawierają kontekst spółki. Zadanie w tle nie korzysta z przypadkowego kontekstu HTTP.
8. Testy integracyjne PostgreSQL obejmują dwie spółki: odczyt przez cudzy RecId, zapis obcego DataAreaId, powiązanie między spółkami, zmianę aktywnej spółki, brak członkostwa oraz równoległą numerację.

### Eksport do księgowości — granica odpowiedzialności

ERP przygotowuje, waliduje i zatwierdza dokument roboczy do przekazania. Księgowość odpowiada za wystawienie/zaksięgowanie dokumentu w uzgodnionym procesie. Kontrakt wymaga potwierdzenia docelowego programu, formatu i sposobu zwrotu numeru/statusu; nie implementować przypadkowego CSV jako gotowej integracji.

Proponowane stany robocze: Draft → ApprovedForExport; eksport ma osobny stan Pending/Succeeded/Failed. Wygenerowanie pliku nie oznacza potwierdzenia importu. Zapisywać identyfikator paczki, wersję formatu, spółkę, wynik, czas i autora. Ponowienie tej samej paczki nie powinno skutkować drugim dokumentem po stronie odbiorcy; wymaga to uzgodnienia z systemem księgowym. Po zatwierdzeniu utrwalić snapshot danych i kwot, a ponowne otwarcie lub nową wersję rejestrować jawnie.

### Zmiana kolejności prac

Pierwszy pakiet: specyfikacja i ADR wielofirmowości oraz własności Identity → PostgreSQL Code First z danymi startowymi dwóch spółek → autoryzacja i audyt w kontekście spółki → numeracja → pionowy proces CRM i sprzedaży → kontrakt eksportu. Usunięcie ujawnionych stałych poświadczeń pozostaje pilnym zadaniem zabezpieczającym obecną aplikację.

## 1. Cel i granice analizy

Cel: rozwijać istniejący ERP ASP.NET Core MVC w konwencji AX2012; przejść z MSSQL i modelu utrzymywanego przez scaffolding na PostgreSQL i Code First; uruchamiać aplikację i bazę w Dockerze na VPS OVH.

Pierwszy obszar biznesowy: CRM → szansa → oferta → zamówienie sprzedaży → faktura. Projekt spina sprzedaż, zakupy, produkcję i pracę. Magazyn zostaje uproszczony.

Przejrzano projekt, rejestrację usług, konteksty, migracje, modele kluczowych dokumentów, kontrolery sprzedaży, serwis fakturowania, numerację i audyt. Nie badano schematu ani danych działającej bazy. Obecność klasy lub kontrolera nie stanowi dowodu, że proces działa od początku do końca.

Repozytorium nadrzędne: `https://github.com/webistapl/Gr8B.git`, lokalna gałąź skonfigurowana jako `master`. Katalog aplikacji jest podkatalogiem repozytorium. Nie publikowano zmian ani zgłoszeń.

Weryfikacja: `dotnet build Gr8B.csproj --no-restore --nologo -v quiet` zakończył się niepowodzeniem przy kopiowaniu DLL: MSB3027/MSB3021, plik `bin/Debug/net9.0/Gr8B.dll` zajęty przez inny proces. Wynik zawiera 129 ostrzeżeń i 2 błędy kopiowania; nie jest potwierdzeniem poprawnego pełnego builda ani błędu kompilacji C#. Nie zatrzymywano działającej aplikacji. Audyt NuGet opiera się na lokalnych zasobach restore, nie na świeżym przywróceniu pakietów.

Przed analizą w drzewie roboczym były lokalne zmiany w `Models/AppDbContext.cs` i `appsettings.json`; nie modyfikowano ich. Nowym rezultatem tej pracy jest niniejszy dokument.

## 2. Stan obecny

| Obszar | Zaobserwowany stan | Znaczenie |
|---|---|---|
| Platforma | Jeden projekt Web, .NET 9, EF Core 9.0.6 | Wspólne wdrożenie i silne powiązanie warstw |
| UI | MVC/Razor, Bootstrap, jQuery, DataTables, współdzielony layout i menu | Rozwijać obecny interfejs w konwencji AX, bez obowiązkowej zmiany na SPA |
| Dane | Duży częściowy `AppDbContext`, mapowania w `OnModelCreating`, osobne rozszerzenia modeli | Punkt wyjścia do Code First istnieje, lecz źródło prawdy i konfiguracje wymagają uporządkowania |
| Dostawca bazy | `UseSqlServer` dla `AppDbContext` i `AuthDbContext` | Zmiana providera obejmuje oba konteksty |
| Tożsamość | ASP.NET Core Identity oraz modele AspNet* w kontekście biznesowym | Trzeba określić właściciela tabel i migracji |
| CRM | Modele leadów, aktywności, kontaktów i dwa modele szans | Brak jednego uzgodnionego modelu procesu |
| Sprzedaż | Oferty i pozycje, zamówienia i pozycje, faktury i pozycje; kontrolery CRUD | Są elementy procesu, ale nie potwierdzono kompletnego łańcucha konwersji |
| Projekt | `ProjTable`, powiązania sprzedaży, `ProjectDocumentRelation` | Dobry punkt startu, wymaga egzekwowania spójności |
| Zakupy / produkcja / praca | Modele `PurchOrder`, `ProdOrder`, `WorkCard` | Nie należy utożsamiać modeli z gotowymi modułami |
| Dostarczanie | W przeglądanym zakresie nie znaleziono Dockerfile, Compose, pipeline ani projektu testowego | Potrzebny powtarzalny build, testy i wdrożenie |

## 3. Najważniejsze ustalenia code review

Priorytety: P0 — przed udostępnieniem środowiska; P1 — przed uznaniem procesu za działający; P2 — uporządkowanie i utrzymanie.

| Priorytet | Dowód w kodzie | Problem i oczekiwany kierunek |
|---|---|---|
| P0 | `Program.cs`, inicjalizacja administratora | Hasło administratora jest wpisane w kod. Usunąć stałe poświadczenia; bootstrap kontrolowany konfiguracją i sekretem. Jeśli konto zostało utworzone, zmienić jego hasło. |
| P0 | `SalesQuotationTablesController`, `SalesInvoiceTablesController`, `Program.cs` | Brak widocznej ochrony tych kontrolerów przez Authorize i globalnej polityki wymagającej logowania. Wprowadzić domyślną autoryzację, jawne wyjątki i polityki operacji. |
| P0 | AJAX oferty: `AddLineAjax`, `UpdateLineInline` | Brak widocznego ValidateAntiForgeryToken; brak walidacji stanu dokumentu przed zmianą pozycji. Zweryfikować routing zagnieżdżonego kontrolera, zabezpieczyć działające endpointy. |
| P1 | `Engine/NumberSequenceService.cs`, `Engine/SalesInvoiceService.cs` | Fakturowanie wywołuje jednoparametrowe GetNextNumberAsync, które rzuca NotImplementedException. To blokada tej ścieżki tworzenia faktury. |
| P1 | `SalesOrdersController.CreateInvoice`, `Engine/UserContextService.cs` | Użytkownicy ustawiani na sztywno, m.in. 666 i 11. Usunąć wartości zastępcze, powiązać użytkownika Identity z pracownikiem. |
| P1 | `Middleware/AuditMiddleware.cs` | Claim NameIdentifier parsowany do long; Identity używa klucza string. Dla identyfikatora nienumerycznego audyt nie ustali użytkownika. Rozdzielić identyfikator konta i RecId pracownika. |
| P1 | `Engine/SalesInvoiceService.cs` | Netto liczone Qty × SalesPrice, bez uwzględnienia kopiowanych rabatów. Brak uzgodnionej reguły VAT i zaokrągleń; termin 30 dni, kurs 1 i TaxGroupId 1 są stałe. |
| P1 | `SalesOrdersController.CanCreateInvoiceAsync`, enumy w serwisie | Anulowanie sprawdzane przez wartość 7, w serwisie LineStatus.Cancelled ma inną wartość. Identyfikatory słowników nie mogą zastępować stabilnych kodów biznesowych. |
| P1 | `Engine/SalesInvoiceService.cs` | Kontrola istniejącej faktury przez odczyt przed zapisem nie gwarantuje odporności na równoległe żądania. Potrzebna transakcyjność, ograniczenia i idempotencja. Obecna reguła blokuje także fakturowanie częściowe. |
| P1 | `SalesInvoiceTablesController.Edit/DeleteConfirmed` | Ogólny CRUD umożliwia zapis flag księgowania i kwot oraz usunięcie dokumentu bez widocznej blokady stanu. Utrwalona faktura wymaga niezmienności i jawnej ścieżki korekty. |
| P1 | `Migrations/20250624085933_SyncModelWithDatabase.cs` | Up usuwa tabele Identity. Wszystkie znalezione migracje Designer wskazują AppDbContext. Nie uruchamiać tej historii na docelowej bazie bez wyjaśnienia. |
| P1 | `Models/AppDbContext.cs` | SQL Server: getdate, sysutcdatetime, newid, datetime, money, widoki. Samo UseNpgsql nie wystarczy. |
| P1 | `Models/CrmOpportunityTable.cs`, `Models/SalesOpportunity.cs` | Dwa modele szans, różne typy RecId i różna reprezentacja etapów. Uzgodnić model kanoniczny i ewentualne mapowanie danych. |
| P1 | modele projektu i dokumentów | Szansa nie ma jawnego powiązania projektu/oferty; oferta ma SalesOrderId, co wymaga ustalenia kardynalności. ProdOrder i WorkCard nie mają bezpośredniego ProjectId. |
| P2 | `Models/ProjectDocumentRelation.cs` | DocumentType + DocumentId nie zapewnia FK do każdego rodzaju dokumentu. Rejestr powiązań nie powinien być jedyną gwarancją integralności. |
| P2 | `Gr8B.csproj`, wynik build | Stare Microsoft.AspNet.Identity.EntityFramework 2.2.4 wprowadza EF6 i ostrzeżenia zgodności; build zgłasza też NU1903 dla AutoMapper 14.0.0. Uporządkować zależności i wykonać świeży audyt. |

## 4. Proponowana architektura

Modularny monolit: jeden produkt i wdrożenie, logiczne moduły CRM, Sales, Projects, Procurement, Production, WorkManagement oraz wspólne Identity, numeracja i audyt. W pierwszych zmianach można wydzielać odpowiedzialności w obecnym projekcie; osobne projekty tworzyć tam, gdzie pomagają egzekwować granice.

Warstwy: Web (kontrolery/ViewModels) → Application (przypadki użycia i transakcje) → Domain (reguły i przejścia stanów); Infrastructure implementuje zapis EF, integracje i usługi techniczne. Kontroler nie ustala kwot faktury, numeru dokumentu ani legalności przejścia statusu. Nie wprowadzać ogólnego repozytorium jedynie jako opakowania DbContext.

Propozycja platformy: .NET 10 LTS, zgodne wersje EF Core 10 i Npgsql EF Core 10, aktualne poprawki w uzgodnionej linii. .NET 9 zakończył wsparcie 10 listopada 2026. Źródła: [polityka .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [Npgsql 10](https://www.npgsql.org/efcore/release-notes/10.0.html).

## 5. Konwencje AX2012 i model procesu

- RecId jako techniczny bigint; osobne numery biznesowe dokumentów; nagłówek i pozycje; słowniki, grupy i parametry modułów.
- Interfejs: lista → szczegóły, panel akcji, sekcje nagłówka i siatka pozycji, odnośniki do dokumentów źródłowych, filtrowanie i zapisane widoki.
- Rozdzielić etap szansy, stan oferty, stan realizacji zamówienia i stan faktury. Zmiany stanów przez operacje biznesowe, z walidacją i historią.
- Kody statusów stabilne; wartości RecId słowników nie są kontraktem logiki.
- Rozważyć docelowe nazwy AX: SalesTable/SalesLine, PurchTable/PurchLine, ProdTable, CustInvoiceJour/CustInvoiceTrans. To propozycja słownika, nie polecenie masowej zmiany nazw. Najpierw zatwierdzić mapę istniejących nazw.
- DataAreaId i unikalność numerów w obrębie spółki, jeśli potwierdzona zostanie wielofirmowość. Dane współdzielone i dane spółki określić jawnie; kontrolować także zapis i powiązania między spółkami.
- Techniczny token współbieżności dla edytowalnych dokumentów; można zachować pojęcie RecVersion, implementacja musi działać na PostgreSQL.

Przebieg docelowy:

1. Rejestracja szansy, klienta/potencjalnego klienta, osoby odpowiedzialnej, wartości i aktywności.
2. Utworzenie projektu w uzgodnionym momencie; kolejne dokumenty dziedziczą kontekst projektu.
3. Oferta z pozycjami, cenami, rabatami, walutą, terminami i historią wersji wysłanych klientowi.
4. Akceptacja oferty tworzy zamówienie z zachowaniem źródła nagłówka i pozycji; ponowienie żądania nie tworzy duplikatu.
5. Realizacja zamówienia z możliwością powiązania zakupów, produkcji i pracy w projekcie. Zakres pierwszej wersji tych modułów ograniczyć do uzgodnionych operacji.
6. Utworzenie faktury roboczej z wybranych ilości. Zatwierdzenie utrwala dane kontrahenta, adresy, ceny, rabaty, podatki i kurs oraz numer dokumentu. Nie oznacza automatycznie księgowania w księdze głównej.
7. Podgląd projektu pokazuje dokumenty i sumy według jasno określonych kategorii. Nie dodawać wartości oferty, zamówienia i faktury jako jednego przychodu.

Kardynalności do uzgodnienia: wiele ofert/wersji na szansę, zamówienia z oferty, częściowe fakturowanie, faktury zbiorcze oraz projekt na nagłówku czy na pozycjach. Nie utrwalać przypadkowego ograniczenia 1:1 z obecnego kodu.

Uproszczony magazyn: kartoteka towarów/usług i jednostek, ilości zamówione/wykonane/zafakturowane. Poza pierwszym zakresem: zaawansowane rezerwacje, partie, numery seryjne, lokalizacje WMS i wycena zapasu. Ustalić, czy wymagane jest potwierdzenie wykonania/dostawy przed fakturowaniem.

## 6. Plan Code First i PostgreSQL

1. Zinwentaryzować rzeczywisty schemat MSSQL: FK, indeksy, widoki, triggery, procedury, kolacje i dane słownikowe. Kod nie dowodzi ich pełnego stanu.
2. Uzgodnić kanoniczne encje i właściciela każdej tabeli; szczególnie Identity, faktury, szanse i numeracje.
3. Utrzymywać mapowania w IEntityTypeConfiguration; zatrzymać regenerowanie modeli ze schematu jako podstawowy sposób rozwoju.
4. Ustalić typy: daty biznesowe date, chwile audytu UTC/timestamptz; decimal/numeric z jawną precyzją i regułami zaokrągleń; jawne limity długości tekstów.
5. Przenieść SQL domyślnych wartości i widoki; zweryfikować generowanie RecId, zachowanie NULL, indeksy unikalne, porównywanie tekstu i nazwy identyfikatorów PostgreSQL.
6. Utworzyć nową historię migracji PostgreSQL dla zatwierdzonego modelu. Zachować historię MSSQL jako materiał historyczny; nie usuwać jej bez analizy baz, na których była wykonywana.
7. Jeśli potrzebne dane: ETL do stagingu, mapa kluczy, raport odrzuceń, kontrola liczności/FK/kwot i ustawienie sekwencji ponad przeniesione RecId; próba migracji na kopii.
8. Kontrolowany cutover: zatrzymanie zapisów, backup, transfer końcowy, walidacja i decyzja o uruchomieniu. Powrót po nowych zapisach w PostgreSQL wymaga osobnego planu; samo przełączenie connection string nie wystarcza.
9. Testy integracyjne na rzeczywistym PostgreSQL w kontenerze. EF InMemory nie weryfikuje zachowania relacyjnego ani semantyki providera.

## 7. Backlog — propozycja GitHub

Źródło origin wskazuje GitHub. Propozycja: Issues i Projects, relacje rodzic–dziecko, pola typu pracy oraz priorytetu. Dokładna konfiguracja i dostępne poziomy hierarchii zależą od ustawień konta; alternatywnie relacje utrzymywać w treści zgłoszeń. Nie utworzono jeszcze zgłoszeń ani tablicy.

| Epic | Feature | Przykładowa user story | Przykładowe taski |
|---|---|---|---|
| E01 Fundament | Tożsamość i dostęp | Jako administrator nadaję uprawnienia do operacji | Domyślna autoryzacja, polityki, CSRF, mapowanie konta do pracownika |
| E01 Fundament | Dane Code First | Jako operator uruchamiam nową bazę z migracji | ADR, konfiguracje EF, PostgreSQL, migracje obu kontekstów |
| E01 Fundament | Numeracja i audyt | Jako użytkownik otrzymuję unikalny numer i historię zmian | Kontrakt numeracji, transakcje, retry, ograniczenia, testy równoległości |
| E02 CRM | Szanse i aktywności | Jako handlowiec prowadzę szansę w etapach | Model kanoniczny, lista i karta, odpowiedzialność, historia |
| E03 Sprzedaż | Oferty | Jako handlowiec przygotowuję i wersjonuję ofertę | Kalkulacja pozycji, statusy, wersja wysłana, prezentacja dokumentu |
| E03 Sprzedaż | Konwersja do zamówienia | Jako handlowiec tworzę zamówienie z zaakceptowanej oferty | Powiązania pozycji, walidacja, transakcja, idempotencja |
| E03 Sprzedaż | Fakturowanie | Jako uprawniona osoba utrwalam fakturę z zamówienia | Ilości do fakturowania, kalkulacja, snapshot danych, niezmienność |
| E04 Projekty | Dokumenty projektu | Jako kierownik widzę dokumenty realizacji i ich status | FK, propagacja projektu, widok dokumentów, definicje sum |
| E05 Operacje | Dostarczenie na OVH | Jako operator wdrażam i odtwarzam aplikację | Obrazy, Compose, CI/CD, sekrety, monitoring, backup i próba restore |

Szablon story: cel użytkownika, zakres i wyłączenia, reguły, dane i statusy, kryteria Given/When/Then, scenariusze błędów, uprawnienia, zależności i dowody testów. Task jest konkretną zmianą techniczną realizującą story. Nie przypisywać estymacji przed ustaleniem zakresu i danych do migracji.

## 8. Pierwsze zlecenie dla Claude Code

**FND-001 — stabilny i bezpieczny punkt wyjścia.** Realizować małymi PR, bez przepisywania całego ERP i bez wdrożenia produkcyjnego.

1. Odtworzyć build oraz zapisać bazowy wynik ostrzeżeń i błędów. Zweryfikować SDK oraz zależności; zaproponować osobny PR aktualizacji platformy do uzgodnionej wersji LTS.
2. Usunąć stałe hasło administratora. Przygotować jawny bootstrap z sekretu, walidacją wyniku i bez logowania hasła.
3. Włączyć domyślne wymaganie logowania; jawnie oznaczyć niezbędne akcje publiczne. Wdrożyć polityki odczytu i zapisu oferty/faktury, w tym endpointów AJAX, oraz ochronę CSRF.
4. Ujednolicić bieżącego użytkownika; odrzucać operacje wymagające pracownika, gdy powiązanie nie istnieje. Nie używać zastępczych identyfikatorów.
5. Dodać testy integracyjne dostępu: anonimowy odczyt/zapis odrzucony; brak uprawnienia odrzucony; poprawne uprawnienie dozwolone; modyfikacja bez tokenu CSRF odrzucona; audyt identyfikuje właściwe konto/pracownika.
6. Przygotować ADR dotyczący Identity i mapę zależności tabel, zanim zmieni się historię migracji.

Kryteria odbioru: aplikacja buduje się na zadeklarowanym SDK; brak stałych poświadczeń i zastępczych użytkowników w objętych operacjach; testy zabezpieczeń przechodzą; istniejące logowanie działa; brak destrukcyjnych migracji; PR zawiera opis zmian, komendy i wyniki walidacji oraz znane ograniczenia.

Następne zlecenie: fundament PostgreSQL i Code First, po rozstrzygnięciu transferu danych i wielofirmowości. Dopiero potem pełna ścieżka sprzedaży.

## 9. Code review i peer review

Claude Code implementuje pojedyncze uzgodnione story/taski i przygotowuje PR z dowodami testów. Codex przygotowuje specyfikacje, analizuje diff i testy oraz przekazuje uwagi z priorytetem, miejscem w kodzie, skutkiem i sposobem weryfikacji poprawki.

Review funkcjonalny sprawdza scenariusze użytkownika, konwencje AX, stany, powiązania źródłowe i projekt. Review techniczny sprawdza transakcje, współbieżność, idempotencję, pieniądze, autoryzację, migracje, utrzymanie i regresje. Uwagi uznaje się za zamknięte po sprawdzeniu poprawki, a nie po samym opisie autora.

Warunek merge: zaakceptowane kryteria story, przechodzące wymagane CI i brak nierozwiązanych usterek blokujących. Odbiór biznesowy przez właściciela procesu jest osobnym krokiem. Nie łączyć automatycznie pozytywnego review z publikacją na produkcji.

## 10. Cel wdrożeniowy OVH

Na początek Docker Compose: reverse proxy z TLS, kontener aplikacji i PostgreSQL w prywatnej sieci. Publicznie udostępniony tylko reverse proxy. Przypięte wersje obrazów, trwałe dane PostgreSQL i klucze ASP.NET Data Protection, sekrety poza Git, ograniczone uprawnienia użytkowników i kontenerów.

Migracje wykonuje kontrolowany krok wdrożenia z osobnymi uprawnieniami, nie każda instancja aplikacji przy starcie. CI buduje, uruchamia testy i publikuje wersjonowany obraz; wdrożenie ma weryfikację zdrowia i plan powrotu zgodny z migracją danych.

Logi strukturalne na stdout, identyfikator żądania, monitoring błędów, miejsca i dostępności. Backup szyfrowany poza VPS, retencja, alerty oraz regularny test odtworzenia. RPO/RTO ustalić biznesowo; zależnie od nich dobrać backup i archiwizację WAL.

Jeden VPS jest pojedynczym punktem awarii. Taki start jest możliwy, lecz nie zapewnia wysokiej dostępności; wymaganie HA oznacza rozszerzenie infrastruktury. Standard enterprise na tym etapie oznacza przede wszystkim kontrolę integralności, bezpieczeństwo i odtwarzalność.

## 11. Otwarte decyzje

1. Potwierdzenie GitHub jako miejsca backlogu i docelowych zasad pracy z PR.
2. Pusta nowa baza czy migracja istniejących danych, ich wolumen i dopuszczalny przestój.
3. Jedna firma czy wiele spółek; użytkownicy, słowniki i dokumenty współdzielone.
4. Moment utworzenia projektu i możliwość szans/ofert bez projektu.
5. Wiele zamówień na ofertę, fakturowanie częściowe/zbiorcze, zaliczki i korekty.
6. Dokumenty robocze czy rzeczywiste faktury, jurysdykcja, integracje księgowe/KSeF i granica odpowiedzialności ERP.
7. Charakter sprzedaży: towary, usługi, produkcja na zamówienie; wymagane dostawy przed fakturą.
8. Liczba użytkowników, wolumen dokumentów, budżet OVH, RPO/RTO i wymagania dostępności.

Nie rozstrzygać tych punktów przypadkową strukturą istniejącej tabeli. Kwestie prawne fakturowania wymagają osobnej weryfikacji aktualnych przepisów przy specyfikacji modułu.
