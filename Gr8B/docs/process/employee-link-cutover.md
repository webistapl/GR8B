# US-002 — przejście na jawne powiązanie konta z pracownikiem

[US-002](https://github.com/webistapl/GR8B/issues/22) pozostaje otwarte po zamknięciu TSK-003 i TSK-004. Obecny magazyn wykonawcy porównuje e-mail konta z e-mailami aktywnych pracowników globalnie. [ADR-001](../architecture/ADR-001-postgresql-ownership.md) przewiduje jawne powiązanie w spółce.

## Przegląd gotowości danych

[Zapytanie wstępne](../../../tools/employee-link-preflight.sql) opisuje aktualny mechanizm na izolowanej kopii bazy. Raport zlicza aktywne członkostwa według spółki i rozróżnia brak konta Identity, brak kandydata, jednego kandydata oraz wielu kandydatów. Jeden kandydat nadal wymaga potwierdzenia przez administratora. Zapytanie zwraca wyłącznie sumy i działa w trybie odczytu. Nie wymaga połączenia z produkcją.

Przykład uruchomienia przy skonfigurowanym lokalnym połączeniu `psql` do kopii ERP:

```sh
psql --set ON_ERROR_STOP=1 --file tools/employee-link-preflight.sql
```

## Podział wdrożenia

1. **Własność pracownika i provisioning.** Najpierw potwierdź właściciela rekordu pracownika i przygotuj jawne przypisanie do aktywnego członkostwa. Konto Identity pozostaje globalne. Przydział w A nie działa w B. Administrator wskazuje pracownika po weryfikacji, a historia zachowuje kto i kiedy nadał lub cofnął powiązanie. Migracja przygotowuje strukturę bez przypisywania na podstawie poczty.
2. **Przełączenie wykonawcy.** Gdy istnieją jawne przypisania, rozwiąż pracownika na podstawie tekstowego ID konta i zweryfikowanej spółki. Brak lub cofnięcie przypisania blokuje operację wymagającą pracownika. Operacja wymagająca samego konta zachowuje identyfikator konta. E-mail po przełączeniu nie bierze udziału w przypisaniu.
3. **Zadania w tle.** Sprawdź konto delegujące, aktywne członkostwo i pracownika w tej samej spółce dla każdej kolejnej operacji zadania. Decyzję o kontekście systemowym i prawo do zapisu konkretnego dokumentu weryfikuj oddzielnie. Historia zachowuje konto, pracownika i spółkę zgodnie z kontraktem operacji.

## Dowody odbioru

- Dwie spółki w jednej bazie. To samo konto ma pracownika w A, a w B bez przypisania otrzymuje odmowę mimo identycznego e-maila. Po jawnym przypisaniu w B zapis używa właściwego pracownika B.
- Zmiana e-maila konta lub pracownika pozostawia jawne powiązanie. Dwóch pracowników z takim samym e-mailem nie nadaje uprawnień.
- Cofnięcie członkostwa albo przypisania działa przy następnej operacji HTTP i kolejnej operacji delegowanego zadania. Odmowa nie zostawia częściowego zapisu.
- Edycja dokumentu zachowuje konto i czas utworzenia. Audyt zapisuje aktualne tekstowe ID konta, pracownika i spółkę. Migracja nie nadpisuje historycznych danych.
- Odbiór oprzyj na rzeczywistym PostgreSQL i testach HTTP po udostępnieniu administracji przypisaniami. Zmiana nie zastępuje odrębnej kontroli praw operacji w US-035.
