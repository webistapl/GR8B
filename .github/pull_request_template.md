## Problem i wynik

Opisz konkretny problem oraz zachowanie po zmianie.

## Zakres i zgłoszenia

- Story / task:
- Rodzic i zależności (stan, np. PR bazowy):
- Specyfikacja i decyzje:
- Poza zakresem:

Użyj `Closes #...` tylko dla w pełni zakończonego zgłoszenia. PR części tasków nie zamyka całego story.

## Kryteria odbioru i dowody

Jeden wiersz na kryterium zgłoszenia i rodzica, którego dotyczy ta zmiana.

| Kryterium (skrót) | Dowód: test / komenda / plik | Wynik |
|---|---|---|
|  |  |  |

## Walidacja

Podaj wykonane komendy, wyniki i środowisko. Wskaż jawnie sprawdzenia, których nie wykonano.

- [ ] Build i testy lokalnie (liczba zaliczonych / pominiętych):
- [ ] CI na ostatnim SHA: job `restore, build, test` oraz `PostgreSQL migrations (two isolated instances)` (link do runu):
- [ ] Brak sekretów, haseł i connection stringów w zmianie, opisie i logach
- [ ] Testy nie używały bazy produkcyjnej ani bazy użytkownika

## Zmiana schematu (wypełnij, jeśli dotyczy)

- Migracja i jej nazwa:
- Skrypt / odtworzenie od pustej bazy (wynik na izolowanej bazie, CI):
- Ograniczenia powrotu (down / restore):
- Zgodność snapshotu z innymi otwartymi PR-ami z migracjami:

## Review

- Commit SHA objęty review:
- Wynik code review / peer review:
- Uwagi blokujące i dowody ich rozwiązania:

## Wpływ operacyjny

Opisz istotny wpływ na schemat danych, uprawnienia, spółki, konfigurację i wdrożenie. Dla migracji wskaż wynik próby na izolowanej bazie i ograniczenia powrotu.
