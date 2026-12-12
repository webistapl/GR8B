# Gr8B — wspólne instrukcje agentów

## Cel i role

Ten plik obowiązuje w całym repozytorium. Jawne instrukcje użytkownika mają pierwszeństwo.

- Codex domyślnie przygotowuje funkcjonalności, kryteria odbioru i backlog oraz wykonuje code review i peer review prac Claude Code.
- Claude Code domyślnie implementuje wskazany task/story, wykonuje właściwe sprawdzenia i przygotowuje PR z dowodami.
- Nie rozpoczynaj implementacji aplikacji tylko dlatego, że zakończono planowanie. Pracuj w zakresie bieżącego zlecenia.

## Źródła informacji

Przed planowaniem, implementacją lub review przeczytaj [ROADMAP.md](ROADMAP.md), [TASKS.md](TASKS.md), aktualne zgłoszenie GitHub, jego rodzica i zależności oraz wskazaną specyfikację.

Jeżeli bieżące zlecenie użytkownika nie ma zgłoszenia, pracuj w jego jawnym zakresie; nie przypisuj go samowolnie do innego story ani nie wymagaj zgłoszenia do zwykłego pytania lub przeglądu.

- Aktualny stan pracy, zależności, dyskusje i odbiór: [GitHub Issues](https://github.com/webistapl/GR8B/issues) oraz [Projects](https://github.com/users/webistapl/projects/1).
- Uzgodnienia biznesowe D01–D16 i kolejne zaakceptowane zmiany: [procesy](Gr8B/docs/analiza/04-procesy-docelowe-AX2012.md).
- Kontrakty operacji: [specyfikacja](Gr8B/docs/analiza/05-specyfikacja-operacji-sprzedazy-i-projektu.md).
- Zakres bazowy i indeks: [backlog](Gr8B/docs/backlog/README.md), [zgłoszenia](Gr8B/docs/backlog/GITHUB.md).
- `backlog.json` opisuje bazę zakresu, a `github-sync.json` jest potwierdzeniem publikacji. Nie stanowią aktualnej tablicy statusów.
- Przy braku dostępu do GitHub zgłoś, czego nie sprawdzono. Lokalny plik nie potwierdza aktualności zadania. Kontynuuj pracę niezależną od tej blokady.
- Sprzeczność specyfikacji i zgłoszenia wymagającą decyzji biznesowej wskaż do rozstrzygnięcia; nie zgaduj na podstawie starego kodu ani daty pliku.

## Reguły produktu

- Rozwijaj ERP w konwencji AX2012: listy i karty, nagłówek/pozycje, panel akcji, parametry, słowniki, numeracje, jawne przejścia stanów i dzienniki. Uzgadniaj nazwy; nie zmieniaj masowo tabel w niezwiązanym tasku.
- Wiele spółek ma oddzielne dane i numerację. Izolacja obejmuje odczyt, zapis, FK, cache, pliki, zadania w tle i eksport.
- Projekt jest obowiązkowy od potwierdzenia zamówienia. Wiele zamówień tego samego klienta i spółki może należeć do projektu.
- Jedna zaakceptowana wersja oferty tworzy jedno zamówienie. Zamówienia ręczne są dozwolone.
- Rozliczenie obejmuje tylko zaakceptowane dostawy/wykonania. Jeden dokument roboczy dotyczy jednego zamówienia i może zebrać jego kilka realizacji.
- Ceny netto; rabat procentowy przed rabatem kwotowym pozycji; bez rabatu nagłówka. P06 dotyczące walut/zaokrągleń wymaga domknięcia w przypisanych pracach.
- Potwierdzenie realizacji i zatwierdzenie rozliczenia mają osobne prawa; ta sama osoba może mieć oba.
- Gr8B przygotowuje dokumenty robocze i eksport do Comarch ERP Optima. Pobranie pliku nie oznacza importu ani wystawienia faktury. KSeF jest poza projektem.
- Start z pustej bazy PostgreSQL Code First. Bez ETL historycznych danych, zaliczek, pełnej księgowości i zaawansowanego WMS/MRP w pierwszym zakresie.
- P06–P09 pozostają jawnie rozstrzygane przez odpowiednie zadania; nie wymyślaj formatu Optimy, zasad księgowych ani modelu kosztów.

## Reguły techniczne

- Docelowo modularny monolit ASP.NET Core MVC, .NET 10 LTS, zgodne EF Core/Npgsql i PostgreSQL. Repozytorium może nadal używać .NET 9/MSSQL przed wykonaniem zadań modernizacji; sprawdź stan faktyczny.
- Kontrolery obsługują HTTP i wejściowe ViewModels/DTO; serwisy przypadków użycia egzekwują reguły i transakcje. Nie wiąż bezpośrednio encji z polami autorstwa, sum i flag procesu do formularza.
- Dane pieniężne i ilości wymagające dokładności używają decimal z jawną precyzją. Oddziel daty biznesowe od znaczników czasu UTC.
- RecId jest kluczem technicznym, numer dokumentu jest biznesowy, a kody statusów są stabilne. Nie opieraj logiki na przypadkowych RecId słownika.
- Zapisy egzekwują stan dokumentu, wersję, uprawnienie i spółkę na serwerze. Sam filtr UI lub menu nie wystarcza.
- Operacje tworzące dokumenty i zajmujące ilości wymagają atomowości, kontroli współbieżności i bezpiecznego ponowienia. Utrwalonych dzienników nie nadpisuj.
- Konfiguracje EF i migracje są wersjonowane. Nie uruchamiaj automatycznie starej historii MSSQL na nowej bazie ani skryptu usuwającego ostatnią migrację.
- Nie wpisuj sekretów, stałych haseł i zastępczych użytkowników do kodu, logów, dokumentacji ani zgłoszeń.
- Środowisko ma być przenośne Windows/macOS Apple Silicon/Linux. Unikaj zależności od IIS, LocalDB i ścieżek Windows; uwzględnij ARM64/AMD64.

## Git, walidacja i odbiór

- Przed edycją sprawdź gałąź, stan drzewa i różnice. Zachowaj zastane zmiany użytkownika; nie dołączaj ich do własnego commita.
- Używaj małych, tematycznych PR powiązanych z US/TSK. Nie wykonuj force push, destrukcyjnego resetu ani czyszczenia danych jako rutynowej części zadania.
- Stosuj [politykę gałęzi i worktrees](Gr8B/docs/process/branch-policy.md): chroniony master, krótkie gałęzie task/story/fix/docs, squash merge i osobne katalogi implementacji oraz review. Nową pracę opieraj na aktualnym origin/master po scaleniu potrzebnej dokumentacji.
- Review wykonuj na konkretnym SHA w czystym worktree; kolejne commity wymagają oceny wpływu. Udokumentowane review na tym samym koncie nie jest formalnym approval drugiej osoby. Decyzję o merge podejmuje właściciel repozytorium.
- Przed migracją, bootstrapem, testem i uruchomieniem sprawdź docelową bazę. Weryfikuj na izolowanym środowisku; start obecnej aplikacji może inicjalizować konta i role.
- Z katalogu głównego: `dotnet restore Gr8B.sln`, następnie `dotnet build Gr8B/Gr8B.csproj --no-restore`. Jeżeli działająca aplikacja blokuje DLL, użyj odrębnego katalogu wyjścia i opisz sposób sprawdzenia.
- Uruchamiaj adekwatne istniejące testy. Istotne testy integralności, migracji i współbieżności wykonuj na rzeczywistym PostgreSQL, nie wyłącznie EF InMemory. Nie deklaruj testu na Macu lub w Optimie bez rzeczywistego wykonania.
- Dla dokumentacji sprawdź odnośniki i spójność reguł. Walidator backlogu: `powershell -NoProfile -File Gr8B/docs/backlog/Sync-GitHubBacklog.ps1 -Mode Validate` na Windows; przy dostępnym PowerShell 7 można użyć `pwsh`.
- Tryby publikacji skryptu modyfikują GitHub. Nie uruchamiaj ich rutynowo podczas implementacji; istniejący backlog nie wymaga ponownego tworzenia.
- PR zawiera problem i zmianę zachowania, zakres, powiązane zgłoszenia, wykonane komendy/wyniki oraz realne ograniczenia. Nie deklaruj sukcesu na podstawie samego builda.
- Review podaje priorytet, miejsce w kodzie, skutek i sposób sprawdzenia poprawki. Zamknięcie uwagi wymaga sprawdzenia zmiany i dowodów.
- Ukończenie taska nie zamyka automatycznie story. Done wymaga kryteriów, odpowiednich sprawdzeń i rozwiązania uwag blokujących. Merge nie oznacza wdrożenia produkcyjnego.
