# Gr8B — gałęzie, PR i worktrees

Status: zasady zaakceptowane przez użytkownika 12 grudnia 2026. Faktycznie zastosowane ustawienia GitHub i wynik weryfikacji są zapisane w [github-branch-state.json](github-branch-state.json).

## 1. Główna gałąź i nazwy

`master` pozostaje główną gałęzią integracyjną. Zmiany trafiają do niej przez niewielkie PR. Na obecnym etapie nie utrzymujemy stałej gałęzi develop ani gałęzi staging/production. Środowiska wdrażają konkretny commit/obraz; wersje wydania oznaczamy tagami, np. v0.1.0, gdy rzeczywiście nastąpi wydanie.

| Wzorzec | Zastosowanie |
|---|---|
| `task/tsk-001-admin-security` | Jeden task |
| `story/us-004-postgresql-foundation` | Małe story z powiązanymi taskami |
| `fix/tsk-xxx-description` | Poprawka powiązana ze zgłoszeniem |
| `docs/description` | Dokumentacja lub specyfikacja |

Przykładowe nazwy nie są informacją, że gałęzie już istnieją. Zakres i kryteria są w GitHub. Nie używamy trwałych gałęzi nazwanych claude/codex jako zastępstwa gałęzi zadaniowych.

## 2. Cykl pracy

1. Po scaleniu wymaganej dokumentacji sprawdź stan GitHub, uprawnienia, zależności i czystość docelowego worktree.
2. Wykonaj fetch i utwórz nową gałąź od aktualnego origin/master. Współzależne PR stosuj tylko jawnie, z właściwą bazą i opisem zależności.
3. Claude Code implementuje uzgodniony zakres i otwiera draft PR z US/TSK, opisem zachowania oraz dowodami walidacji.
4. Codex wykonuje code review i peer review konkretnego SHA. Wynik zawiera SHA, sprawdzenia, ustalenia i nieweryfikowane obszary. Nowe commity wymagają oceny ich wpływu i odpowiedniego ponowienia review.
5. Claude poprawia uwagi; reviewer sprawdza poprawki. Odbiór taska nie zamyka automatycznie całego story.
6. Właściciel repozytorium decyduje o scaleniu po sprawdzeniu kryteriów i wyniku review. Używa squash merge.
7. GitHub usuwa gałąź zdalną po merge. Lokalne gałęzie i worktrees usuwa się dopiero po upewnieniu się, że nie zawierają niezapisanej pracy. Nie stosuj wymuszonego usuwania jako rutynowego sprzątania.

Nie wykonujemy force push. Aktualizację opublikowanej gałęzi bazą preferujemy przez zwykły merge origin/master; rebase można stosować przed publikacją. Rebase wymagający przepisywania opublikowanej historii nie jest zwykłą aktualizacją.

## 3. Ochrona master

Docelowy aktywny ruleset obejmuje refs/heads/master:

- Wymagany PR przed scaleniem.
- Wymagane rozstrzygnięcie wątków review.
- Zablokowane usunięcie głównej gałęzi i aktualizacje non-fast-forward.
- Brak skonfigurowanych wyjątków bypass.
- Repozytorium dopuszcza wyłącznie squash merge i automatyczne usuwanie gałęzi po merge.

**Obecnie wymaganych formalnych approvals: 0.** Oba narzędzia korzystają z konta właściciela, a autor nie może formalnie zatwierdzić własnego PR. Review Codexa jest udokumentowanym wynikiem merytorycznym; nie udajemy zatwierdzenia przez drugą osobę. Po dodaniu odrębnego uprawnionego reviewera można zmienić wymóg.

**Wymagane checki CI są aktywne od 13 grudnia 2026:** `restore, build, test` oraz `PostgreSQL migrations (two isolated instances)`. Ruleset wymaga aktualnej bazy master i sukcesu obu checków wystawionych przez GitHub Actions (app 15368); nie ma wyjątków bypass. Stan potwierdzono odczytem API po konfiguracji w TSK-058: [dowód](required-checks-state.json). Poprzedni github-branch-state.json pozostaje historycznym zapisem konfiguracji z 12 grudnia.

Ruleset nie zastępuje kryteriów odbioru, merytorycznego review ani decyzji właściciela o merge. Administrator może zmienić konfigurację repozytorium; nie traktujemy jej jako izolacji od właściciela konta.

Źródła mechanizmów: [GitHub rulesets](https://docs.github.com/en/rest/repos/rules), [ograniczenie własnego approval](https://docs.github.com/en/pull-requests/how-tos/review-pull-requests/approving-a-pull-request-with-required-reviews).

## 4. Osobne katalogi robocze

Git worktree pozwala pracować na różnych wersjach jednego repozytorium w oddzielnych katalogach. Worktrees mają oddzielne pliki, indeks i HEAD, lecz współdzielą obiekty i referencje repozytorium. Nie są osobnymi klonami ani granicą bezpieczeństwa. [Dokumentacja Git](https://git-scm.com/docs/git-worktree).

Przyjęte role:

| Katalog | Rola |
|---|---|
| Dotychczasowy checkout | Zachowanie obecnej pracy użytkownika i gałęzi dokumentacji |
| `Gr8B-worktrees/claude` obok repozytorium | Implementacja kolejnych tasków na ich gałęziach |
| `Gr8B-worktrees/codex` obok repozytorium | Review konkretnego commita PR w detached HEAD |

Katalogi worktrees są względem katalogu głównego repozytorium pod `../Gr8B-worktrees/claude` oraz `../Gr8B-worktrees/codex`. Na Macu wybierz odpowiedni katalog roboczy; nie kopiuj katalogów worktrees wraz z Windowsowymi plikami .git. Sklonuj repozytorium i utwórz worktrees ponownie.

Początkowy stan utworzenia worktrees zapisano w [rejestrze](local-worktrees.json). To historyczny snapshot, nie informacja o bieżącej gałęzi ani stanie PR #114. Przed rozpoczęciem zadania potwierdź merge potrzebnej dokumentacji na GitHub i czystość worktree poleceniami Git. Właściciel może zlecić Codexowi wykonanie merge; Developer nie organizuje tego jako części implementacji.

Po scaleniu PR #114, z czystego worktree Claude:

```text
git fetch origin
git switch -c task/tsk-001-admin-security origin/master
```

Uruchamiaj narzędzie z katalogu worktree obok Gr8B.sln, aby wczytało instrukcje. Nie uruchamiaj implementacji z dawnej gałęzi dokumentacji. Jeżeli nazwa gałęzi lub katalog już istnieje, sprawdź jego stan zamiast nadpisywać go lub używać opcji force.

Review PR w czystym worktree Codexa, przykład z numerem zastępowanym właściwym PR:

```text
git fetch origin pull/NUMER/head
git switch --detach FETCH_HEAD
git rev-parse HEAD
```

Porównaj otrzymany SHA z aktualnym head PR, a wynik review przypisz do tego SHA. Nie przełączaj brudnego worktree ani nie wykonuj automatycznego stash/reset. Nie commituj poprawek autora z checkoutu review; przekaż uwagi do gałęzi implementacyjnej.

Każdy worktree ma własne artefakty builda. Współbieżne uruchomienia wymagają odrębnych portów i odizolowanych baz/Compose project names. Sam osobny katalog nie izoluje połączenia do bazy ani kontenerów. Review dokumentacji nie uruchamia aplikacji, migracji ani bootstrapu.

## 5. Powiązanie z instrukcjami i backlogiem

Wspólne reguły są w głównym AGENTS.md, przebieg odbioru w TASKS.md, a szablon nowego PR w .github/pull_request_template.md. Prawdziwy stan zadań pozostaje w GitHub. Konfiguracja checków nie oznacza odbioru całej US-029; kryteria, dowody zmian schematu i review pozostają wymagane.
