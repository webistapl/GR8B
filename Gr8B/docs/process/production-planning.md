# Planowanie produkcji wyrobu w projekcie (US-024, TSK-047, TSK-048)

Zakres: wzorzec prostej BOM/marszruty, zlecenie produkcyjne z własnym planem operacji i komponentów, źródło sprzedaży, zwolnienie. Raportowanie wykonania i braków (US-025), pełne MRP, planowanie zdolności i księgowy WIP są poza zakresem.

## Model (nowe tabele; starych tabel `ProdOrder*`, `Route*`, `BOMLine` nie ruszam)

Stare tabele produkcyjne nie mają spółki, kluczy obcych ani spójnych typów (m.in. tekstowy `ProdOrderId` w pozycjach), więc nowy model jest osobny, a stary nie jest wykorzystywany przez nowe zlecenia:

- `ProductionTemplate` (+ `…Operation`, `…Component`): wersjonowany wzorzec wyrobu w spółce, z ilością bazową; operacje z godzinami i komponenty z ilością na ilość bazową. Wersja jest niezmienna — zapis tworzy kolejną wersję i dezaktywuje poprzednią (poprzednie zostają).
- `ProductionOrder`: spółka, numer z numeracji `PRD`, projekt (złożony FK spółka+projekt), opcjonalna pozycja sprzedaży, wyrób, jednostka (z kartoteki), ilość, wzorzec źródłowy (informacyjnie), terminy, odpowiedzialny, stan, token wersji.
- `ProductionOrderOperation` i `ProductionOrderComponent`: plan zlecenia — **kopia** wzorca przeskalowana do ilości zlecenia (`ilość × ilość zlecenia / ilość bazowa`; godziny do 2, ilości do 4 miejsc). Zlecenie nie czyta wzorca po utworzeniu, więc późniejsze zmiany wzorca ani jego wierszy nie zmieniają planu historycznego. Można też wpisać plan ręcznie (nie razem ze wzorcem).
- `ProductionOrderStatusChange`: dziennik zmian stanu (Create/Plan/Release/Cancel), powód obowiązkowy przy anulowaniu.
- Wszystkie relacje są kluczami obcymi i ograniczeniami CHECK w bazie (ilość > 0, terminy, stany, jednostki i kartoteki z FK, brak tekstowych sierot).

## Reguły

- Stany: Utworzone → Zaplanowane → Zwolnione; Anulowane (z dowolnego, z powodem, o ile nie zgłoszono wykonania). Stany Rozpoczęte/Zgłoszone/Zamknięte dojdą z raportowaniem (US-025). Plan wymaga co najmniej jednej operacji; zwolnienie wymaga aktywnego projektu i nie pomija planowania.
- Źródło sprzedaży: pozycja potwierdzonego, niezanulowanego zamówienia tego samego projektu i spółki, **tego samego wyrobu**. Łączna ilość niezanulowanych zleceń do jednej pozycji nie przekroczy jej ilości (zamówiono − anulowano); komunikat pokazuje istniejące zlecenia. Kontrola idzie pod blokadą zamówienia sprzedaży, więc równoległe zapisy nie przekroczą zapotrzebowania.
- Komponenty mają własne ilości z planu; **nie** podlegają limitowi 1:1 względem sprzedaży. Zapotrzebowanie na komponenty projektu to suma planów niezanulowanych zleceń (`ComponentDemandAsync`).
- Bramka dla wykonania: `EnsureAcceptsExecutionAsync` odrzuca zlecenie niezwolnione, anulowane i spoza spółki — z niej skorzysta US-025. `IProductionProgressReader` (domyślnie brak wykonania) zablokuje anulowanie zleceń z zgłoszonym wykonaniem.
- Zlecenie nie jest dostawą ani wykonaniem sprzedaży: nie zmienia ilości rozliczalnej klienta.

## Prawa (propozycja do uzgodnienia z właścicielem procesu)

`Production.Plan` (wzorce, tworzenie, planowanie, anulowanie) i `Production.Release` (zwolnienie do wykonania) — osobne, domyślnie odmowa.

## Ograniczenia i otwarte

- Brak edycji planu po utworzeniu (korekta = anulowanie i nowe zlecenie); do uzgodnienia, czy potrzebna jest edycja w stanie Utworzone.
- Operacje nie mają jeszcze stanowisk/zasobów i kosztu; nie wyceniam pracy (bramka P08). Powiązanie karty wykonania z operacją produkcji (OP11-B) wymaga US-025.
- Stare tabele `ProdOrder*`/`Route*`/`BOMLine` pozostają nieużywane; ich losem (migracja lub usunięcie) powinien zdecydować właściciel procesu.

Testy: `PostgreSqlProductionTests`. Migracja `ProductionPlanning`.
