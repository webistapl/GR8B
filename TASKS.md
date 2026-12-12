# Gr8B — wybór zadania, wykonanie i review

Ten plik określa sposób pracy. Nie utrzymujemy tutaj ręcznych statusów, listy aktywnych zadań ani kopii komentarzy z GitHub.

Zasady gałęzi, ochrony master, squash merge i osobnych katalogów pracy: [polityka Git](Gr8B/docs/process/branch-policy.md). Używaj szablonu PR z .github/pull_request_template.md.

## Gdzie sprawdzać stan

- [Projects](https://github.com/users/webistapl/projects/1): typ pracy, priorytet, wydanie, gotowość i stan realizacji.
- [User stories](https://github.com/users/webistapl/projects/1/views/3): kryteria scenariuszy i zależności.
- [Ready tasks](https://github.com/users/webistapl/projects/1/views/4): kandydaci do rozpoczęcia; sprawdź także rodzica, zależności i blokady.
- [Delivery board](https://github.com/users/webistapl/projects/1/views/5): praca nad scenariuszami; ukończenie taska nie oznacza ukończenia story.
- [Indeks zgłoszeń](Gr8B/docs/backlog/GITHUB.md): trwałe powiązania identyfikatorów z numerami GitHub.

Pole Readiness oznacza gotowość do rozpoczęcia, a Status stan pracy. Nie traktuj samej etykiety, starego zrzutu JSON ani tekstu tego pliku jako dowodu ukończenia zależności.

## Przed rozpoczęciem

1. Odczytaj aktualne zgłoszenie GitHub, rodzica i zależności. Sprawdź uwagi, przydział i inne PR, aby nie dublować pracy.
2. Porównaj zakres ze specyfikacją, decyzjami i aktualnym kodem. Zapisz identyfikatory US/TSK i granice zmiany.
3. Zweryfikuj warunki gotowości, dostęp do środowisk testowych i potrzebne rozstrzygnięcia biznesowe. Przy blokadzie opisz ją w zgłoszeniu, z wpływem i następnym krokiem.
4. Sprawdź gałąź, zmiany użytkownika i bazę PR. Wybierz niewielki zakres możliwy do oceny.

## Przekazanie do Claude Code

Zlecenie zawiera:

- Linki do story i taska, właściwej wersji specyfikacji oraz zakresu PR.
- Cel użytkownika, reguły, wymagane stany i uprawnienia, zakres spółki oraz wyłączenia.
- Kryteria odbioru, istotne scenariusze błędów i sposób weryfikacji.
- Zależności i blokady, w tym nierozstrzygnięte parametry Optimy lub księgowości.

Claude Code przygotowuje implementację i PR z dowodami. Nie rozszerza samodzielnie zakresu na kolejne story ani nie zmienia uzgodnień biznesowych w celu dopasowania ich do kodu.

## Code review i peer review przez Codex

1. Przeczytaj zgłoszenie, specyfikację, cały diff i dowody walidacji; sprawdź aktualną bazę PR.
   W czystym worktree review sprawdź konkretny head SHA PR i zapisz go przy wyniku. Nie przeglądaj niezacommitowanej pracy autora jako rzekomej treści PR.
2. Oceń funkcjonalność: przepływ dokumentu, konwencję AX, stany, źródła, ilości, kalkulację i skutki dla projektu.
3. Oceń rozwiązanie techniczne: uprawnienia, spółki, integralność, transakcje, współbieżność, ponowienia, migracje i utrzymanie.
4. Każda istotna uwaga zawiera priorytet, miejsce w kodzie, skutek i oczekiwany sposób sprawdzenia poprawki. Oddziel usterkę od sugestii.
5. Po poprawce sprawdź nowy diff i odpowiednie dowody. Nie zamykaj uwagi wyłącznie na podstawie deklaracji autora.

## Odbiór i aktualizacja GitHub

- PR opisuje wynik, powiązane US/TSK, wykonane komendy i wyniki, ograniczenia i wpływ migracji. Brak możliwości testu jest jawny.
- Task może zostać ukończony po spełnieniu jego zakresu. Story wymaga wszystkich kryteriów, zadań i rozwiązania uwag blokujących.
- Nie dodawaj `Closes` dla całego story do PR realizującego tylko część jego tasków. Dokumentacyjny PR nie zamyka zadań implementacji.
- Po odbiorze aktualizuj zgłoszenie/Projects i zależności. Jeżeli nie masz uprawnienia lub dostępu, podaj gotowe podsumowanie i wskaż, że status nie został zapisany.
- Zmiana zakresu wymaga spójnej aktualizacji zgłoszenia i specyfikacji. Nie odtwarzaj backlogu skryptem publikacji jako rutynowego sposobu zmiany statusu.
- Merge i odbiór implementacji nie są równoznaczne z wdrożeniem produkcyjnym.

## Punkt startowy

Pierwszy uzgodniony zakres implementacji: [US-001](https://github.com/webistapl/GR8B/issues/21) i [TSK-001](https://github.com/webistapl/GR8B/issues/52), według [instrukcji Claude Code](Gr8B/docs/backlog/CLAUDE-FIRST-TASK.md). To wskazanie kolejności, nie deklaracja ich aktualnego statusu — sprawdź GitHub przed pracą.
