# Planowanie produkcji wyrobu w projekcie (US-024, TSK-047, TSK-048)

Zakres US-024: wzorzec prostej BOM/marszruty, zlecenie produkcyjne z własnym planem operacji i komponentów, źródło sprzedaży, zwolnienie. Pełne MRP, planowanie zdolności i księgowy WIP są poza zakresem.

## Model (nowe tabele; starych tabel `ProdOrder*`, `Route*`, `BOMLine` nie ruszam)

Stare tabele produkcyjne nie mają spółki, kluczy obcych ani spójnych typów (m.in. tekstowy `ProdOrderId` w pozycjach), więc nowy model jest osobny, a stary nie jest wykorzystywany przez nowe zlecenia:

- `ProductionTemplate` (+ `…Operation`, `…Component`): wersjonowany wzorzec wyrobu w spółce, z ilością bazową; operacje z godzinami i komponenty z ilością na ilość bazową. Wersja jest niezmienna — zapis tworzy kolejną wersję i dezaktywuje poprzednią (poprzednie zostają).
- `ProductionOrder`: spółka, numer z numeracji `PRD`, projekt (złożony FK spółka+projekt), opcjonalna pozycja sprzedaży, wyrób, jednostka (z kartoteki), ilość, wzorzec źródłowy (informacyjnie), terminy, odpowiedzialny, stan, token wersji.
- `ProductionOrderOperation` i `ProductionOrderComponent`: plan zlecenia — **kopia** wzorca przeskalowana do ilości zlecenia (`ilość × ilość zlecenia / ilość bazowa`; godziny do 2, ilości do 4 miejsc). Zlecenie nie czyta wzorca po utworzeniu, więc późniejsze zmiany wzorca ani jego wierszy nie zmieniają planu historycznego. Można też wpisać plan ręcznie (nie razem ze wzorcem).
- `ProductionOrderStatusChange`: dziennik zmian stanu (Create/Plan/Release/Cancel), powód obowiązkowy przy anulowaniu.
- Wszystkie relacje są kluczami obcymi i ograniczeniami CHECK w bazie (ilość > 0, terminy, stany, jednostki i kartoteki z FK, brak tekstowych sierot).

## Reguły

- Stany: Utworzone → Zaplanowane → Zwolnione → Rozpoczęte → Zgłoszone jako zakończone → Zamknięte; Anulowane (z powodem, o ile nie zgłoszono wykonania). Rozpoczęte, zakończone i zamknięte opisuje sekcja US-025. Plan wymaga co najmniej jednej operacji; zwolnienie wymaga aktywnego projektu i nie pomija planowania.
- Źródło sprzedaży: pozycja potwierdzonego, niezanulowanego zamówienia tego samego projektu i spółki, **tego samego wyrobu**. Łączna ilość niezanulowanych zleceń do jednej pozycji nie przekroczy jej ilości (zamówiono − anulowano); komunikat pokazuje istniejące zlecenia. Kontrola idzie pod blokadą zamówienia sprzedaży, więc równoległe zapisy nie przekroczą zapotrzebowania.
- Komponenty mają własne ilości z planu; **nie** podlegają limitowi 1:1 względem sprzedaży. Zapotrzebowanie na komponenty projektu to suma planów niezanulowanych zleceń (`ComponentDemandAsync`).
- Bramka dla wykonania: `EnsureAcceptsExecutionAsync` odrzuca zlecenie, które nie jest zwolnione lub rozpoczęte, oraz zlecenie spoza spółki. `IProductionProgressReader` blokuje anulowanie zleceń ze zgłoszonym wykonaniem.
- Zlecenie nie jest dostawą ani wykonaniem sprzedaży: nie zmienia ilości rozliczalnej klienta.

## Prawa (propozycja do uzgodnienia z właścicielem procesu)

`Production.Plan` (wzorce, tworzenie, planowanie, anulowanie) i `Production.Release` (zwolnienie do wykonania) — osobne, domyślnie odmowa.

## Ograniczenia i otwarte

- Brak edycji planu po utworzeniu (korekta = anulowanie i nowe zlecenie); do uzgodnienia, czy potrzebna jest edycja w stanie Utworzone.
- Operacje nie mają jeszcze stanowisk/zasobów i kosztu; nie wyceniam pracy (bramka P08). Powiązanie pracy z operacją produkcji (OP11-B) opisuje [work-orders.md](work-orders.md): godziny zaakceptowanych kart zlecenia pracy powiązanego z operacją są pokazane w operacji („Praca z kart”), osobno od zgłoszeń operacji, i blokują anulowanie zlecenia produkcyjnego.
- Stare tabele `ProdOrder*`/`Route*`/`BOMLine` pozostają nieużywane; ich losem (migracja lub usunięcie) powinien zdecydować właściciel procesu.

Testy: `PostgreSqlProductionTests`. Migracja `ProductionPlanning`.

## Raportowanie wykonania i braków (US-025, TSK-049, TSK-050)

- **Dwa osobne dzienniki.** `ProductionOperationReport` — wykonanie operacji: data, jawnie podane godziny i znacznik „operacja zakończona”. `ProductionOutputReport` — wynik wyrobu: ilość dobra i braki. Zakończenie wszystkich operacji **nie** uznaje wyrobu za gotowy; wynik trzeba zgłosić i zatwierdzić osobno.
- **Wynik wymaga decyzji kierownika.** Wykonawca zgłasza (Zgłoszony); kierownik zatwierdza albo odrzuca (powód obowiązkowy). Liczą się tylko zatwierdzone i nieodwrócone zgłoszenia. Autor, data, decydujący i powód zostają w wierszu; ilości są niezmienne, a decyzja jednorazowa (CHECK w bazie). Braki wymagają przyczyny.
- **Nadwyżka.** Zatwierdzenie, które przekroczyłoby ilość zlecenia, wymaga jawnej decyzji (`acceptSurplus`) i dodatkowego prawa `Production.Surplus`; nadwyżka jest zapisana w zgłoszeniu (`SurplusQty`).
- **Odwrócenie** (`ProductionReportReversal`): jedno na raport (indeksy unikalne), z powodem; dotyczy raportów operacji i zatwierdzonych wyników; wymaga prawa `Production.Reverse`. Oczekujących wyników się nie odwraca (zatwierdź lub odrzuć). Po zgłoszeniu zakończenia odwrócenia są zamknięte.
- **Stany zlecenia.** Pierwsze zgłoszenie zmienia Zwolnione → Rozpoczęte (wpis „Start” w dzienniku). „Zgłoś zakończenie” (prawo `Production.Approve`) wymaga zatwierdzonej ilości dobrej > 0, braku zgłoszeń oczekujących na decyzję oraz powodu, gdy zatwierdzono mniej niż zlecono; „Zamknij” — po zakończeniu. Wykonanie przyjmuje tylko zlecenie zwolnione lub rozpoczęte z tej samej spółki, a operacja musi należeć do tego zlecenia (złożony FK). Cały zapis idzie pod blokadą wiersza zlecenia; powtórzenie z tym samym kluczem nie dubluje wpisu.
- **Sprzedaż bez zmian (OP03-C).** Zakończona produkcja nie tworzy wykonania sprzedaży, dokumentu rozliczeniowego ani ilości do rozliczenia — jedynym źródłem jest potwierdzenie dostawy klientowi.
- **Koszty (P08).** Godziny to czas zgłoszony, bez stawek i kosztu; wyceny produkcji nie ma, dopóki nie uzgodniono modelu kosztów.
- **Prawa (propozycja):** `Production.Report`, `Production.Approve`, `Production.Reverse`, `Production.Surplus` — osobne, domyślnie odmowa.
- Ograniczenia: brak zużycia komponentów i wydań materiałów (poza zakresem); anulowanie zlecenia ze zgłoszonym wykonaniem jest odrzucane (anulowanie niewykonanej części do doprecyzowania); brak raportu poza oknem Zwolnione/Rozpoczęte.

Testy: `PostgreSqlProductionExecutionTests` (część klasy `PostgreSqlProductionTests`). Migracja `ProductionExecution`.
