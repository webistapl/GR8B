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
