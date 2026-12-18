# Prawa operacji w spółce (US-035 / TSK-065)

Model praw do operacji biznesowych, niezależny od ról Identity. Katalog: `Gr8B/Security/OperationRights.cs` (14 praw ze specyfikacji 05, sekcja 15; kody są stabilne).

## Zasady

- **Domyślnie odmowa.** Prawo przysługuje, gdy jednocześnie: spółka jest aktywna, konto jest jej aktywnym członkiem i ma aktywny przydział prawa w tej spółce (`IOperationRightService.HasAsync`).
- **Zakres spółki.** Przydział (`erp.OperationRightAssignment`) ma `CompanyRecId`; prawo w DEV1 nie działa w DEV2. Prawo można nadać tylko aktywnemu członkowi.
- **Serwer, nie menu.** Akcje chroni `[RequireOperationRight("Kod.Prawa")]` (spółka jak w `[RequireCompany]`: zapisy wymagają jawnej spółki; brak członkostwa i prawa = 403). Zadania w tle i eksport wywołują `HasAsync(konto, spółka, prawo)`.
- **Bez pamięci podręcznej.** Każde sprawdzenie czyta bazę, więc odebranie prawa lub członkostwa działa od następnej operacji.
- **Admin nie jest obejściem.** Rola Admin administruje przydziałami (polityka UserAdministration), ale sama nie daje żadnego prawa operacji.
- **Rozdzielność (D16).** `SalesFulfillment.Confirm` i `SalesProposal.Approve` są niezależne; jedno konto może mieć oba tylko przez dwa jawne przydziały.
- **Macierz rola–prawo** (`erp.RoleOperationRight`) jest szablonem: „Nadaj prawa wg szablonu roli” tworzy osobne, audytowane przydziały w jednej spółce. Sama macierz nie daje dostępu, a jej późniejsza zmiana nie zmienia istniejących przydziałów.
- **Audyt.** Każda zmiana przydziału lub macierzy trafia do dziennika `erp.OperationRightChangeLog` (tylko dopisywanie) w tej samej transakcji; przydział używa tokenu wersji (xmin), a cofnięty wiersz jest zachowany.

## Ekrany (rola Admin)

- `Admin/Companies/{id}/Rights` — członkowie spółki i liczba ich praw; `.../Rights/Member/{userId}` — nadawanie i odbieranie; `.../Rights/History` — historia.
- `Admin/OperationRights/Matrix` — macierz rola–prawo.

## Zakres tego zadania i ograniczenia

- Mechanizm jest gotowy, ale **nie jest jeszcze założony na istniejące akcje** (zamówienia, projekty, oferty): wymagałoby to przydziałów produkcyjnych, które trzeba uzgodnić z właścicielem procesu (bramka gotowości zgłoszenia #121). Chronione przejścia stanów (potwierdzenie realizacji, zatwierdzenie rozliczenia) założą atrybut w swoich zadaniach.
- Macierz startuje pusta; żadne prawa nie są przydzielane automatycznie ani seedowane.
- Testy: PostgreSQL (`PostgreSqlOperationRightsTests`) z prawdziwymi żądaniami HTTP przez kontroler próbny.
