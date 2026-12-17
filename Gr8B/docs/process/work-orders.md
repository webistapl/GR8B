# Zlecenia pracy projektu (US-026, OP-11)

Zakres: TSK-051 (model i karta zlecenia) i TSK-052 (zwolnienie, wstrzymanie, zamknięcie) z FE-12 / EP-05. Karty wykonania i akceptacja (US-027, TSK-053/054) oraz zakupy i produkcja (FE-10, FE-11) nie są częścią tej zmiany.

## Zasady

- Zlecenie (`WorkOrder`) należy do spółki i projektu (złożony FK do projektu), ma numer z numeracji `WRK` spółki, odpowiedzialnego, terminy i plan czasu w godzinach (jawny czas; rejestrator i wycena to P08). Zadanie samodzielne nie wymaga zlecenia produkcji.
- Opcjonalne powiązanie z pozycją sprzedaży wymaga, by zamówienie było w tej samej spółce i miało ten sam projekt. Powiązanie ze zleceniem produkcyjnym dojdzie z US-024 (model produkcji jeszcze nie istnieje).
- Stany: `Draft → Released ⇄ OnHold`, `Draft/Released/OnHold → Cancelled`, `Released/OnHold → Closed`. Powód jest wymagany przy wstrzymaniu i anulowaniu (także CHECK w bazie). Stany końcowe: `Closed`, `Cancelled`.
- Treść edytuje się tylko w stanie roboczym. Każda zmiana stanu idzie z tokiem wersji (xmin); przestarzała wersja daje konflikt. Zmiany stanu trafiają do dziennika `WorkOrderStatusChange` (tylko dopisywanie).
- `WorkOrderRules.AcceptsExecution` — nowe wykonanie jest dopuszczalne wyłącznie na zleceniu zwolnionym; wstrzymanie blokuje je od razu.
- Zamknięcie sprawdza niezaakceptowane karty przez `IWorkCardReader`. Do czasu US-027 domyślna implementacja zgłasza 0; moduł kart podmienia ją, a zamknięcie nie pominie otwartych kart (brak trybu „zamknij mimo to" — wymagałby decyzji właściciela procesu).
- Prawa: tworzenie i edycja — `Project.Maintain`; zwolnienie, wstrzymanie, wznowienie, anulowanie i zamknięcie — `WorkOrder.Release`.
- Zlecenie pracy nie jest dostawą ani wykonaniem sprzedaży klientowi i nie zmienia ilości rozliczalnej.

Testy: `PostgreSqlWorkOrderTests`.
