# Potwierdzenie zamówienia z projektem (OP-02 / TSK-026)

Operacja `SalesOrders/Confirm` (serwis `SalesOrderConfirmationService`) potwierdza zamówienie robocze i wiąże je z projektem w jednej transakcji.

## Zasady

- **Prawo:** `SalesOrder.Confirm` w spółce (`[RequireOperationRight]`); rola Admin nie zastępuje prawa.
- **Projekt:** dokładnie jedno z dwóch: istniejący (ta sama spółka i klient, aktywny) albo nowy (nazwa unikalna w spółce, priorytet ze słownika, kierownik domyślnie opiekun zamówienia, waluta i klient z zamówienia, numer `PRJ` ze spółki). Projekt nie powstaje przy otwarciu formularza; błąd nie zostawia projektu.
- **Warunki:** klient aktywny w spółce, waluta, co najmniej jedna aktywna pozycja z aktywnym towarem i jednostką, dodatnia ilość, rabat 0–100%, kwota pozycji zgodna z ilością/ceną/rabatem.
- **Wynik:** powiązanie zamówienia z projektem, zmiana stanu na `CONFIRMED` (wymagany aktywny wpis słownika o tym kodzie) i wpis dziennika `SalesOrderConfirmation` z migawką pozycji (`SalesOrderConfirmationLine`: kod i nazwa towaru, jednostka, ilość, cena, rabat, kwota). Edycja kartotek nie zmienia migawki. Dziennik jest tylko do dopisywania; `(zamówienie, wersja)` i `(zamówienie, klucz żądania)` są unikalne.
- **Współbieżność i idempotencja:** token wersji zamówienia (xmin) z formularza; zmiana po otwarciu formularza to konflikt. Klucz żądania generowany przy otwarciu formularza: ponowienie zwraca poprzedni wynik (także równoległe), bez drugiego projektu i wpisu.
- **Blokada po potwierdzeniu:** nagłówek zamówienia (edycja, usunięcie) i pozycje są zablokowane. Zmiana warunków i anulowanie reszty to TSK-027.
- **Bramka profilu finansowego (US-032 / P06):** `IFinanceProfileGate` odrzuca potwierdzenie, dopóki profil walut i zaokrągleń nie jest zatwierdzony. Do czasu #116 bramka domyślnie odmawia; tylko w środowisku Development/Testing `Finance:TestProfileEnabled=true` otwiera ją dla profilu testowego (w produkcji ignorowane).

## Ograniczenia

- Reguł profilu finansowego nie wymyślano; zatwierdzanie profilu to #116.
- Brak pojęcia „faza/stan projektu dopuszczający nowe zamówienia” w słownikach: wymagany jest tylko aktywny projekt tego klienta; wyjątki dla wstrzymanych i zamkniętych projektów wymagają uzgodnienia.
- Poziom podatku i rozliczenie nie należą do tego zadania.

# Zmiana potwierdzonych warunków i anulowanie reszty (TSK-027 / OP-04)

- **Stany zmieniają akcje, nie edycja:** `Reopen` (CONFIRMED → REVISION, powód obowiązkowy), `Confirm` ponownie (REVISION → CONFIRMED, nowa wersja potwierdzenia, ten klient i projekt), `RevertRevision` (odrzucenie zmian: pozycje i nagłówek wracają do ostatniego potwierdzenia, dodane w trakcie pozycje są usuwane). Każda akcja trafia do dziennika `SalesOrderStatusChange`; CHECK w bazie wymaga powodu dla Reopen/RevertRevision. Wymagane prawo: `SalesOrder.Confirm`.
- **Stare potwierdzenie jest niezmienne:** nowa wersja to nowy wiersz dziennika z własną migawką.
- **Wykonanie jako dolna granica:** `IOrderExecutionReader` zwraca zaakceptowaną ilość pozycji. Ponowne potwierdzenie odrzuca ilość poniżej wykonania i anulowanej reszty, anulowanie pozycji z wykonaniem, zmianę klienta, projektu i (przy wykonaniu) waluty. Do czasu dzienników realizacji (TSK-031) implementacja zwraca 0; TSK-031 podmienia ją na prawdziwy odczyt.
- **OP-04, anulowanie reszty:** `CancelRemainder` zwiększa `SalesOrderLine.QtyCancelled` (zamówiona ilość i potwierdzenia bez zmian), tylko do niewykonanej reszty `ilość − wykonanie − anulowano`, z powodem, w dzienniku `SalesOrderRemainderCancellation`; token wersji pozycji zapobiega podwójnemu anulowaniu, CHECK w bazie pilnuje `0 ≤ anulowano ≤ zamówiono`. Wykonane ilości dalej wymagają rozliczenia.
- **Brak swobodnego CRUD stanu i usunięcia:** stan nie jest polem formularza; potwierdzone zamówienie (i jego pozycje) nie da się usunąć fizycznie (FK z dziennika) ani przez kontroler.
- **Poza zakresem (brak danych w repo):** czynne zlecenia zakupu/produkcji przypisane do anulowanej reszty (kryterium US-014 nr 4) wymagają powiązań, których jeszcze nie ma; do czasu ich wprowadzenia operacja nie sprawdza takich przypisań.

# Agregacja ilości i stanu wykonania (TSK-028)

`OrderProgress.Summarize` (czysta funkcja) liczy dla zamówienia: zamówiono, anulowano, zaakceptowano (netto), otwarta reszta = `max(0, zamówiono − anulowano − zaakceptowano)` oraz stan wykonania: niewykonane / wykonane częściowo / wykonane / reszta anulowana. Stan wykonania jest odrębny od stanu potwierdzenia (CONFIRMED/REVISION). Anulowana ilość nigdy nie jest liczona jako wykonanie (zamówiono 10, wykonano 4, anulowano 6 → wykonane 4, reszta 0, anulowane 6), a wykonanie ponad zamówioną ilość jest oznaczane, nie ukrywane. Karta zamówienia pokazuje te wartości. Odrzucanie zmian poniżej wykonania jest w `SalesOrderConfirmationService` i `EditLine` (TSK-027).

## TSK-031 — dziennik realizacji (OP-03)

- Wpis (`SalesFulfillment`) dotyczy jednego potwierdzonego zamówienia i ma numer per zamówienie oraz `RequestKey` (bezpieczne ponowienie). Pozycje: towar (miejsce/odbiorca dostawy) albo usługa (opis, osoba akceptująca), opcjonalnie dowód (np. WZ, protokół).
- Zapis wymaga prawa `SalesFulfillment.Confirm`; dozwolony tylko dla zamówienia w stanie `CONFIRMED` (nie roboczego, nie `REVISION`).
- Pozostała ilość = zamówiona − anulowana − zaakceptowana. Wpis z jedną błędną pozycją jest odrzucany w całości.
- Współbieżność: ilości są serializowane blokadą wiersza zamówienia (`FOR UPDATE`), więc równoległe wpisy i anulowanie reszty nie przekroczą zamówionej ilości.
- Sama produkcja, karta pracy ani dostawa nie tworzą dokumentu rozliczenia ani eksportu; do rozliczenia liczy się wyłącznie zaakceptowana ilość z dziennika.
- Testy: `PostgreSqlFulfillmentTests` (częściowa dostawa, nadrealizacja, atomowość, stan zamówienia, równoległość i ponowienia, CHECK-i, HTTP z prawem).

## TSK-032 — odwrócenia wpisów realizacji

- Wpis dziennika jest niezmienny. Korekta to osobny zapis `SalesFulfillmentReversal` (pozycja wpisu, ilość > 0, powód wymagany, autor, czas UTC, `RequestKey`); wymaga prawa `SalesFulfillment.Reverse` (oddzielnego od potwierdzania).
- Odwrócić można co najwyżej: ilość wpisu − dotychczasowe odwrócenia − ilość zajętą przez dalszy proces. Zajęcie czyta interfejs `IFulfillmentAllocationReader`; do czasu modułu rozliczeń (US-018+) domyślna implementacja nic nie zajmuje i moduł rozliczeń ma ją podmienić.
- `FulfillmentExecutionReader` odejmuje odwrócenia, więc pozostała ilość i status realizacji zamówienia wracają do stanu sprzed wpisu; serializacja tą samą blokadą wiersza zamówienia co potwierdzanie i anulowanie reszty.
- Testy: `PostgreSqlFulfillmentTests` (saldo, zakres, zajęta ilość, równoległość, CHECK-i, HTTP z prawem).

## TSK-033 — dokument roboczy rozliczenia (OP-06)

- `SettlementDraft` obejmuje jedno zamówienie, klienta, projekt, spółkę i walutę (z ostatniego potwierdzenia zamówienia); może zebrać kilka realizacji tego zamówienia. Pozycja wskazuje pozycję zamówienia i wpis dziennika realizacji. Numer nadaje serwer z numeracji `SDR` spółki (brak konfiguracji = czytelny błąd, bez częściowego zapisu). Model nie ma flagi „zafakturowano"; szkic nie tworzy faktury.
- Dostępne do rozliczenia = zaakceptowane (po odwróceniach) − zajęte przez zatwierdzone rozliczenia (`IFulfillmentAllocationReader`). Szkic niczego nie zajmuje; dostępność jest sprawdzana ponownie przy zatwierdzeniu (TSK-035). Wpis z jedną błędną pozycją jest odrzucany w całości.
- Ceny i rabaty pochodzą z migawki potwierdzenia, nie z bieżącej pozycji; kwoty nie są wpisywane ręcznie. Kwota pozycji to udział w kwocie netto pozycji wg ilości. Podatek i brutto nie są liczone — zależą od profilu P06 (US-032) i trafią do zatwierdzenia.
- Tworzenie szkicu wymaga prawa `SalesProposal.Prepare`; zatwierdzenie (`SalesProposal.Approve`) i eksport pozostają za bramką P06.
- Ograniczenia: anulowanie szkicu i edycja szkicu nie są w tym zadaniu; status `Cancelled` jest zarezerwowany w CHECK.
