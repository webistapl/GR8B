# Claude Code — instrukcja pracy nad PR (TSK-058)

Uzupełnia [CLAUDE.md](../../../CLAUDE.md) i [politykę Git](branch-policy.md). Szablon PR: [.github/pull_request_template.md](../../../.github/pull_request_template.md).

## 1. Przed pracą

1. Odczytaj z GitHub zgłoszenie, rodzica (kryteria i bramki gotowości), zależności i specyfikację. Zależność od story jest spełniona dopiero, gdy jej zakres jest scalony do `master`; w przeciwnym razie PR opiera się jawnie na gałęzi zależnej i opisuje to w sekcji „Rodzic i zależności”.
2. Sprawdź stan `origin/master`, otwarte PR-y z migracjami i czystość worktree. Nie pracuj w katalogach innych agentów ani w katalogu właściciela.
3. Gałąź: `task/tsk-NNN-opis` od aktualnego `origin/master` (patrz branch-policy). Bez force push.

## 2. Wymagane sprawdzenia przed PR

| Sprawdzenie | Polecenie / źródło | Dowód w PR |
|---|---|---|
| Build i testy | `dotnet test Gr8B.Tests/Gr8B.Tests.csproj` z katalogu głównego repozytorium | liczba zaliczonych i pominiętych |
| CI | workflow `CI`: job `restore, build, test` oraz `PostgreSQL migrations (two isolated instances)` | link do runu na ostatnim SHA |
| Migracje | job PostgreSQL odtwarza bazy od zera na dwóch instancjach `postgres:17` | nazwa migracji, wynik jobu, uwagi o powrocie |

Testy PostgreSQL korzystają wyłącznie z jednorazowych baz (`GR8B_POSTGRES_TEST_A/B`). Nie uruchamiaj aplikacji, migracji ani bootstrapu na bazie użytkownika, a testów na bazie produkcyjnej. Pominięte testy PostgreSQL lokalnie są normalne; dowód pochodzi z CI i trzeba go wskazać.

## 3. Treść PR

Wypełnij wszystkie sekcje szablonu. W tabeli kryteriów wskaż dla każdego kryterium konkretny test lub plik. Kryterium bez dowodu zapisz jako niewykonane. Nie zmieniaj kryteriów odbioru ani decyzji biznesowych; rozbieżności zgłoś w komentarzu do uzgodnienia.

Draft PR otwieraj od razu po wypchnięciu gałęzi. Komentarz z wynikiem CI dopisz po zakończeniu runu na ostatnim SHA.

## 4. Review i poprawki

Poprawki po review robisz w tym samym PR i tym samym zakresie. Podaj nowy SHA, test dowodzący poprawki i wynik CI. Gdy dwa otwarte PR-y zmieniają migracje, po scaleniu pierwszego zmerguj `master` do drugiego, ułóż wspólny snapshot i ponownie uruchom CI. Scala właściciel repozytorium (squash merge).

## 5. Wymagane checki

Nazwy wymaganych checków w ruleset `master` odpowiadają jobom z `.github/workflows/ci.yml`: `restore, build, test` oraz `PostgreSQL migrations (two isolated instances)`. Wymóg włączono 13 grudnia 2026 na polecenie właściciela po udanych przebiegach obu jobów. Wymagana jest aktualna baza master; źródłem checków jest GitHub Actions (app 15368), bez bypass. Dowód: [required-checks-state.json](required-checks-state.json).
