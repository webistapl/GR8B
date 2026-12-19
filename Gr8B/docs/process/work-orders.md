# Zlecenia pracy projektu (US-026, OP-11)

Zakres: TSK-051 (model i karta zlecenia), TSK-052 (zwolnienie, wstrzymanie, zamknięcie), TSK-053 i TSK-054 (karty wykonania, akceptacja, odwrócenie, agregacja) z FE-12 / EP-05. Zakupy i produkcja (FE-10, FE-11) nie są częścią tej zmiany.

## Zasady

- Zlecenie (`WorkOrder`) należy do spółki i projektu (złożony FK do projektu), ma numer z numeracji `WRK` spółki, odpowiedzialnego, terminy i plan czasu w godzinach (jawny czas; rejestrator i wycena to P08). Zadanie samodzielne nie wymaga zlecenia produkcji.
- Opcjonalne powiązanie z pozycją sprzedaży wymaga, by zamówienie było w tej samej spółce i miało ten sam projekt. Powiązanie ze zleceniem produkcyjnym dojdzie z US-024 (model produkcji jeszcze nie istnieje).
- Stany: `Draft → Released ⇄ OnHold`, `Draft/Released/OnHold → Cancelled`, `Released/OnHold → Closed`. Powód jest wymagany przy wstrzymaniu i anulowaniu (także CHECK w bazie). Stany końcowe: `Closed`, `Cancelled`.
- Treść edytuje się tylko w stanie roboczym. Każda zmiana stanu idzie z tokiem wersji (xmin); przestarzała wersja daje konflikt. Zmiany stanu trafiają do dziennika `WorkOrderStatusChange` (tylko dopisywanie).
- `WorkOrderRules.AcceptsExecution` — nowe wykonanie jest dopuszczalne wyłącznie na zleceniu zwolnionym; wstrzymanie blokuje je od razu.
- Zamknięcie sprawdza niezaakceptowane karty przez `IWorkCardReader` (implementacja `WorkCardReader` liczy karty robocze, przekazane i odrzucone), a zamknięcie nie pominie otwartych kart (brak trybu „zamknij mimo to" — wymagałby decyzji właściciela procesu).
- Prawa: tworzenie i edycja — `Project.Maintain`; zwolnienie, wstrzymanie, wznowienie, anulowanie i zamknięcie — `WorkOrder.Release`.
- Zlecenie pracy nie jest dostawą ani wykonaniem sprzedaży klientowi i nie zmienia ilości rozliczalnej.

Testy: `PostgreSqlWorkOrderTests`.

## US-027 — karty wykonania pracy (TSK-053, TSK-054)

- `WorkExecutionCard` (odrębna od istniejących kart produkcyjnych `WorkCard`): numer w obrębie zlecenia, **wykonawca** i **autor wpisu** rozdzielone, data pracy, jawny czas trwania (0 < h ≤ 24), opcjonalnie ilość z jednostką (razem), wynik i komentarz. Minimalny tryb P08 = jawny czas trwania bez stawek, wyceny i kosztu; ostateczne potwierdzenie trybu należy do właściciela procesu (P08 pozostaje otwarte dla rejestratora i kosztu).
- Cykl: `Draft → Submitted → Approved | Rejected`; `Rejected → (poprawa) → Submitted`; `Draft/Rejected/Submitted → Withdrawn` (powód). Przekazana karta jest zablokowana do edycji. Odrzucenie wymaga powodu i nie zmienia wpisanego czasu. Decyzje trafiają do dziennika `WorkExecutionReview`.
- Nowa karta i przekazanie tylko na zleceniu zwolnionym (wstrzymanie blokuje od razu); decyzja o już przekazanej karcie jest możliwa także na zleceniu wstrzymanym.
- Korekta zaakceptowanej karty = odwrócenie z powodem (`WorkExecutionReversal`, jedno na kartę) i nowy wpis; oryginał zostaje. Zatwierdzona praca = suma godzin kart zaakceptowanych i nieodwróconych, każda karta raz (`IWorkExecutionReader`).
- Numeracja kart i decyzje serializują się blokadą wiersza zlecenia; zmiany kontroluje token wersji karty.
- Prawa: edycja i przekazanie — `WorkExecution.Submit`; akceptacja, odrzucenie, odwrócenie — `WorkExecution.Approve` (to samo konto może mieć oba).
- Akceptacja karty nie tworzy wykonania sprzedaży (`SalesFulfillment`), dokumentu roboczego rozliczenia ani faktury (OP11-E).
- **OP11-B — źródło produkcyjne:** zlecenie pracy może wskazać operację zlecenia produkcyjnego (zamiast pozycji sprzedaży; jedno źródło). Złożone FK wymuszają tę samą spółkę i ten sam projekt oraz przynależność operacji do zlecenia; zlecenie produkcyjne anulowane lub zamknięte nie jest źródłem. Nowa karta takiego zlecenia wymaga zlecenia produkcyjnego zwolnionego lub rozpoczętego (pod blokadą zlecenia produkcyjnego, więc równoległe anulowanie jest widoczne). Zaakceptowane karty (po odwróceniach) są liczone raz — jako praca tej operacji w podsumowaniu produkcji — i nie tworzą zgłoszenia operacji, wykonania sprzedaży ani dokumentu roboczego. Karta niewycofana i nieodwrócona blokuje anulowanie zlecenia produkcyjnego.
- Poza zakresem: koszt i stawki (P08); sumowanie godzin z kart i ze zgłoszeń operacji w jedną liczbę (oba źródła są pokazywane osobno, bez założenia, że opisują inną pracę).

Testy: `PostgreSqlWorkExecutionTests`.

### Zakres wykonawcy i działanie w cudzym imieniu (uwaga z review #171)

Reguła dostępu do kart jest jawna i egzekwowana w serwisie (formularz tylko ją odzwierciedla):

| Operacja | Wykonawca = zgłaszający | Wykonawca ≠ zgłaszający |
|---|---|---|
| Zapis nowej karty | `WorkExecution.Submit` | + `WorkExecution.SubmitForOthers` |
| Edycja, zmiana wykonawcy, przekazanie, wycofanie | `WorkExecution.Submit` | + `WorkExecution.SubmitForOthers` |
| Akceptacja, odrzucenie, odwrócenie | `WorkExecution.Approve` (bez zmian) | `WorkExecution.Approve` |

- Bez dodatkowego prawa odpowiedź to `Forbidden` (HTTP 403), nic się nie zapisuje, a lista wykonawców w formularzu zawiera tylko zgłaszającego. Własnej karty nie można też przepisać na inną osobę bez prawa.
- Ślad: wykonawca (`ExecutorEmployeeId`) i autor wpisu (`CreatedByEmployeeId`/`CreatedByAccount`) są osobne; w dzienniku decyzji i zmian stanu zapisuje się osobę, która faktycznie działa (`ChangedBy*`).
- Prawo `WorkExecution.SubmitForOthers` i opisana reguła zostały uzgodnione z właścicielem procesu (potwierdzenie w rozmowie z implementatorem, 2026-12-18).
- Otwarte: system nie modeluje jeszcze przypisania pracowników do zlecenia pracy (zespół); dopóki go nie ma, każdy z prawem `WorkExecution.Submit` może zgłosić własną pracę do dowolnego zwolnionego zlecenia spółki. Czy ograniczyć to do przypisanych, wymaga decyzji biznesowej.
