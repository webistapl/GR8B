# R0 — odbiór fundamentu

Stan na 17 grudnia 2026. Baza odbioru to `ac4ac3652ebc758bf555efdf959a1856515c0437` na `origin/master`. Odbiór odnosi się do [ROADMAP.md](../../../ROADMAP.md) i sprawdzonych zgłoszeń. Otwarte PR-y podano jako zależności dalszych działań.

## Dowód wykonania

macOS ARM64, SDK .NET 10.0.405. Dwie świeże instancje PostgreSQL 17 w Dockerze, losowe porty dostępne tylko lokalnie i bazy `gr8b_tests`. Kontenery usunięto po testach. Bazy użytkownika pozostały poza próbą.

| Czynność | Wynik |
|---|---|
| `dotnet restore Gr8B.sln` | Powodzenie |
| `dotnet build Gr8B/Gr8B.csproj --no-restore` | 0 błędów, 87 ostrzeżeń |
| `dotnet test Gr8B.Tests --no-restore` z `GR8B_POSTGRES_TEST_A/B` | 201 zaliczonych, 0 nieudanych, 0 pominiętych |

## Stan warunków odbioru

| Obszar | Dowód i pozostałe kryterium |
|---|---|
| Administracja, platforma i migracje | US-001, US-003 i US-004 są zamknięte. Powtórzone testy obejmują autoryzację, współbieżną ochronę ostatniego administratora oraz migracje z pustej bazy w dwóch instancjach. |
| [US-002 — audyt](https://github.com/webistapl/GR8B/issues/22) | Testy PG potwierdzają konto tekstowe, ochronę pól utworzenia i przypadek zapisu projektu w tle. `EmployeeLinkStore` nadal rozpoznaje pracownika po adresie e-mail. Do odbioru potrzebne jest jawne powiązanie konta z pracownikiem w kontekście spółki, audyt aktywnych operacji i potwierdzony kontekst wykonawcy zadań w tle. |
| [US-005 i US-006 — spółki i integralność](https://github.com/webistapl/GR8B/issues/150) | Testy obejmują członkostwo, kontekst żądania, kontakty, oferty i projekty. Mapa dalszych prac jest w [PR #156](https://github.com/webistapl/GR8B/pull/156). Odbiór kolejnych tras i encji wymaga testów aplikacji oraz FK i wersji na danej gałęzi. |
| [US-007 — numeracja](https://github.com/webistapl/GR8B/issues/27) | Testy potwierdzają niezależne spółki, reset roczny oraz współbieżność rezerwacji numeru. Pozostaje test utraty odpowiedzi po zapisaniu dokumentu. Ponowienie tej samej operacji w tej samej spółce ma zwrócić istniejący dokument, bez drugiego dokumentu i numeru. |
| [US-035 — prawa operacji](https://github.com/webistapl/GR8B/issues/120) | #121 i #122 pozostają otwarte. Odbiór obejmuje nadanie oraz odebranie prawa na serwerze, odmowę dla obcej spółki, audyt i niezależność praw potwierdzania realizacji i zatwierdzania rozliczenia. |
| [US-019 — Optima](https://github.com/webistapl/GR8B/issues/39) | [PR #157](https://github.com/webistapl/GR8B/pull/157) przygotowuje rozpoznanie. Właściciel systemu i operator muszą wskazać wersję, moduły, licencjonowane źródło próbek i dostęp do firm testowych. Pierwszą próbę wykonuje się na syntetycznej próbce, a odbiór paczki Gr8B w osobnym kroku po potwierdzeniu kontraktu. Status próby: **zablokowana dostępem i potwierdzeniami**. |

## Kolejność domknięcia R0

1. Odbiór mapy #150 i PR-ów rozwiązujących kolejne luki spółek. Review i dowody przypisuj do aktualnych SHA.
2. Domknięcie US-005 oraz przydziałów i testów US-035. Równolegle w R0 można przygotować jawne powiązanie konta z pracownikiem i kryteria odbioru jego historii. Żadna migracja nie może automatycznie przypisać pracownika na podstawie e-maila bez potwierdzenia.
3. Domknięcie integralności dokumentów i dowód idempotencji utworzenia dokumentu po utracie odpowiedzi. Sam test rezerwacji numeru nie wystarcza do odbioru US-007.
4. Uzyskanie dowodu z Optimy albo utrzymanie jawnej blokady #89. Jawna blokada jest dopuszczona przez roadmapę R0. US-019 pozostaje otwarte do rzeczywistej próby.

**Wynik etapu: odbiór częściowy.** Bazowy build i regresja przeszły. Przejście do formalnego odbioru R1 czeka na pozostałe warunki R0. Prowadzone równolegle prace implementacyjne pozostają na swoich gałęziach.
