#!/usr/bin/env bash
# Pętla kolejki zadań GR8B dla Claude Code.
#
# Każde zadanie: świeża sesja `claude -p`, osobna gałąź task/tsk-NNN-opis od origin/master,
# worktree ../Gr8B-worktrees/claude i draft PR. Skrypt nie merguje, nie robi force push,
# nie uruchamia trybów publikacji backlogu i nie zmienia zgłoszeń poza komentarzem agenta
# przy decyzji biznesowej.
#
# Uruchamiaj z katalogu głównego repozytorium (obok Gr8B.sln):
#   DRY_RUN=1 ./tools/run-gr8b-queue.sh        # pokaż kolejkę, nic nie uruchamiaj
#   MAX_TASKS=1 ./tools/run-gr8b-queue.sh      # jedno zadanie na próbę
#
# Zmienne:
#   MAX_TASKS      maks. liczba zadań w jednym przebiegu (domyślnie 3)
#   MAX_OPEN_PRS   stop, gdy w repo jest tyle otwartych PR-ów lub więcej (domyślnie 25)
#   SKIP_ISSUES    numery zgłoszeń do pominięcia, rozdzielone spacją (domyślnie "72": decyzja biznesowa P06)
#   WORKTREE       katalog worktree agenta (domyślnie ../Gr8B-worktrees/claude)
#   LOG_DIR        logi sesji (domyślnie ../Gr8B-worktrees/logs)
#   CLAUDE_MODEL   opcjonalny model dla claude --model
#   MAX_BUDGET_USD opcjonalny limit kosztu jednej sesji (claude --max-budget-usd)
#   DRY_RUN=1      tylko raport kolejki
set -euo pipefail

MAX_TASKS="${MAX_TASKS:-3}"
MAX_OPEN_PRS="${MAX_OPEN_PRS:-25}"
SKIP_ISSUES="${SKIP_ISSUES-72}"
DRY_RUN="${DRY_RUN:-0}"
REPO="${GR8B_REPO:-webistapl/GR8B}"

root="$(pwd)"
[ -f "$root/Gr8B.sln" ] || { echo "Uruchom z katalogu głównego repozytorium (obok Gr8B.sln)." >&2; exit 1; }
WORKTREE="${WORKTREE:-$root/../Gr8B-worktrees/claude}"
LOG_DIR="${LOG_DIR:-$root/../Gr8B-worktrees/logs}"
selector="$root/tools/next_task.py"

say() { printf '[%s] %s\n' "$(date +%H:%M:%S)" "$*"; }
die() { say "STOP: $*" >&2; exit 1; }

for cmd in gh python3 git; do command -v "$cmd" >/dev/null || die "brak polecenia: $cmd"; done
gh auth status >/dev/null 2>&1 || die "gh nie jest zalogowany (gh auth login)"

if [ "$DRY_RUN" = "1" ]; then
  python3 "$selector" --repo "$REPO" --report --skip "$SKIP_ISSUES"
  next="$(python3 "$selector" --repo "$REPO" --skip "$SKIP_ISSUES" || true)"
  echo
  if [ -n "$next" ]; then say "Następne zadanie: $next"; else say "Brak gotowych zadań: kolejka czeka na merge/zależności."; fi
  exit 0
fi

command -v claude >/dev/null || die "brak polecenia: claude"
docker info >/dev/null 2>&1 || die "Docker nie działa (potrzebny do testów na izolowanym PostgreSQL)"

mkdir -p "$LOG_DIR"
say "Pobieram origin"
git -C "$root" fetch --quiet origin

# Worktree agenta: tworzony raz, w detached HEAD; gałąź zadania zakładana osobno dla każdego taska.
if [ ! -e "$WORKTREE" ]; then
  mkdir -p "$(dirname "$WORKTREE")"
  git -C "$root" worktree add --detach "$WORKTREE" origin/master >/dev/null
  say "Utworzono worktree $WORKTREE"
fi
git -C "$WORKTREE" rev-parse --is-inside-work-tree >/dev/null 2>&1 || die "$WORKTREE nie jest worktree tego repozytorium"
WORKTREE="$(cd "$WORKTREE" && pwd)"

require_clean() {
  local dirty
  dirty="$(git -C "$WORKTREE" status --porcelain)"
  [ -z "$dirty" ] || die "worktree $WORKTREE ma niezapisane zmiany — sprawdź je ręcznie, skrypt ich nie usuwa:
$dirty"
}

open_pr_count() {
  gh api --paginate "repos/$REPO/pulls?state=open&per_page=100" -q '.[].number' | wc -l | tr -d ' '
}

slugify() { # tytuł -> krótki slug ASCII (polskie znaki bez ogonków), do 5 słów
  python3 -c 'import re,sys,unicodedata as u
t=re.sub(r"^\[[^]]*\]\s*","",sys.argv[1]).replace("ł","l").replace("Ł","L")
t=u.normalize("NFKD",t).encode("ascii","ignore").decode().lower()
print("-".join(re.findall(r"[a-z0-9]+",t)[:5]))' "$1"
}

pr_for_branch() {
  gh api "repos/$REPO/pulls?state=all&head=${REPO%%/*}:$1&per_page=1" -q '.[0] | select(.) | "#\(.number) \(.html_url) draft=\(.draft)"'
}

build_prompt() { # $1 nr, $2 TSK, $3 tytuł, $4 gałąź
  cat <<EOF
Realizujesz jedno zgłoszenie GR8B: #$1 ($2) "$3" w repozytorium $REPO.
Pracujesz w worktree $WORKTREE na świeżej gałęzi $4 utworzonej od origin/master. Nie zmieniaj gałęzi ani katalogu.

Obowiązują CLAUDE.md i AGENTS.md (już wczytane). W szczególności:
1. Przeczytaj zgłoszenie #$1 (gh issue view $1 --comments), jego rodzica, każde zgłoszenie z sekcji Dependencies,
   wskazaną specyfikację, ROADMAP.md i TASKS.md. Sprawdź otwarte PR-y dotykające tego obszaru, żeby nie dublować pracy.
2. Zapisz krótki zakres planowanej zmiany i zrealizuj wyłącznie ten task (lub jego jasno opisany wycinek).
3. Jeżeli realizacja wymaga decyzji biznesowej, której nie rozstrzygają zgłoszenie, specyfikacja ani D01–D16
   (np. P06–P09, format Optimy, zasady księgowe, waluty/zaokrąglenia) albo zależność okazuje się niespełniona:
   NIE zgaduj. Dodaj komentarz do zgłoszenia #$1 (gh issue comment) z pytaniem, wariantami i ich skutkami.
   Pierwsza linia komentarza musi być dokładnie: <!-- gr8b-queue:blocked -->
   (po nim pętla pomija zgłoszenie, dopóki ktoś nie odpowie). Nie twórz PR-a, nie commituj i zakończ pracę.
   Pierwsza linia Twojej ostatniej odpowiedzi: BLOCKED: <powód>.
4. Walidacja: dotnet restore Gr8B.sln, dotnet build Gr8B/Gr8B.csproj --no-restore, adekwatne testy.
   Testy integralności, migracji i współbieżności uruchamiaj na izolowanym lokalnym PostgreSQL w Dockerze
   (np. tools/dev-db.sh albo Testcontainers, jeśli testy go używają). Nigdy na bazie produkcyjnej, stagingu, VPS
   ani bazie użytkownika. Nie deklaruj testu, którego nie wykonałeś.
5. Commituj małe, tematyczne zmiany. Wypchnij gałąź zwykłym git push -u origin $4 (bez force).
6. Otwórz DRAFT PR do master: tytuł z $2, w opisie: "Refs #$1", problem i zmiana zachowania, zakres,
   powiązane zgłoszenia, wykonane komendy z wynikami, ograniczenia i czego nie sprawdzono.
   Nie zamykaj story, nie zamykaj zgłoszeń, nie merguj, nie zmieniaj etykiet ani tablicy projektu.
7. Zabronione: merge PR, force push, reset --hard, usuwanie gałęzi/worktree/wolumenów, tryby publikacji
   Sync-GitHubBacklog, wpisywanie sekretów, praca na danych produkcyjnych.
8. Zostaw worktree czysty (wszystko zacommitowane albo nic nie zmienione).
Na koniec podaj jedną linię: PR: <url> albo BLOCKED: <powód>, a pod nią krótkie podsumowanie.
EOF
}

done_issues=""
count=0
while [ "$count" -lt "$MAX_TASKS" ]; do
  open_prs="$(open_pr_count)"
  if [ "$open_prs" -ge "$MAX_OPEN_PRS" ]; then
    say "W repozytorium jest $open_prs otwartych PR-ów (limit $MAX_OPEN_PRS). Czekam na przeglądy i merge."
    break
  fi

  set +e
  next="$(python3 "$selector" --repo "$REPO" --skip "$SKIP_ISSUES $done_issues")"
  rc=$?
  set -e
  if [ "$rc" -eq 3 ]; then
    say "Brak gotowych zadań: pozostałe mają otwarty PR albo czekają na zależności. Czekam na merge."
    say "Podgląd zatoru: DRY_RUN=1 $0"
    break
  fi
  [ "$rc" -eq 0 ] || die "selektor zakończył się błędem ($rc)"

  IFS=$'\t' read -r num tsk title <<<"$next"
  done_issues="$done_issues $num"
  id_lower="$(printf '%s' "${tsk:-issue-$num}" | tr '[:upper:]' '[:lower:]')"
  branch="task/${id_lower}-$(slugify "$title")"

  if git -C "$root" show-ref --verify --quiet "refs/heads/$branch" \
     || git -C "$root" ls-remote --exit-code --heads origin "$branch" >/dev/null 2>&1; then
    say "Pomijam #$num: gałąź $branch już istnieje (lokalnie lub na origin). Sprawdź ją ręcznie."
    continue
  fi

  require_clean
  git -C "$root" fetch --quiet origin
  git -C "$WORKTREE" switch --quiet -c "$branch" origin/master
  base="$(git -C "$WORKTREE" rev-parse --short HEAD)"
  log="$LOG_DIR/$(date +%Y%m%d-%H%M%S)-${id_lower}.log"
  count=$((count + 1))
  say "[$count/$MAX_TASKS] #$num $tsk — $title"
  say "Gałąź $branch od origin/master@$base, log: $log"

  claude_args=(-p --permission-mode acceptEdits --output-format text
    --allowedTools "Read" "Edit" "Write" "Glob" "Grep" "WebFetch"
      "Bash(dotnet:*)" "Bash(git:*)" "Bash(gh:*)" "Bash(docker:*)" "Bash(./tools/*)" "Bash(tools/*)"
      "Bash(ls:*)" "Bash(cat:*)" "Bash(grep:*)" "Bash(find:*)" "Bash(sed:*)" "Bash(head:*)" "Bash(tail:*)"
      "Bash(wc:*)" "Bash(diff:*)" "Bash(mkdir:*)" "Bash(python3:*)" "Bash(psql:*)" "Bash(pwsh:*)"
    --disallowedTools "Bash(gh pr merge:*)" "Bash(gh api -X DELETE:*)" "Bash(gh api -X PUT:*)" "Bash(gh api --method PUT:*)" "Bash(gh api --method DELETE:*)" "Bash(gh issue close:*)"
      "Bash(gh issue edit:*)" "Bash(gh pr ready:*)" "Bash(gh project:*)"
      "Bash(git push --force:*)" "Bash(git push -f:*)" "Bash(git push --force-with-lease:*)"
      "Bash(git reset --hard:*)" "Bash(git clean:*)" "Bash(git branch -D:*)" "Bash(git worktree remove:*)"
      "Bash(git switch:*)" "Bash(git checkout:*)" "Bash(git rebase:*)"
      "Bash(docker volume rm:*)" "Bash(docker system prune:*)" "Bash(rm:*)"
      "Bash(pwsh -NoProfile -File Gr8B/docs/backlog/Sync-GitHubBacklog.ps1 -Mode Publish:*)")
  [ -n "${CLAUDE_MODEL:-}" ] && claude_args+=(--model "$CLAUDE_MODEL")
  [ -n "${MAX_BUDGET_USD:-}" ] && claude_args+=(--max-budget-usd "$MAX_BUDGET_USD")

  set +e
  (cd "$WORKTREE" && build_prompt "$num" "$tsk" "$title" "$branch" | claude "${claude_args[@]}") 2>&1 | tee "$log"
  crc=${PIPESTATUS[0]}
  set -e

  pr="$(pr_for_branch "$branch" || true)"
  if [ -n "$pr" ]; then
    say "#$num: PR $pr"
  elif grep -q '^BLOCKED:' "$log"; then
    say "#$num: zablokowane — $(grep -m1 '^BLOCKED:' "$log")"
  else
    say "#$num: sesja zakończona (kod $crc) bez PR-a. Sprawdź log $log i gałąź $branch."
  fi

  # Powrót do detached origin/master tylko przy czystym drzewie; zmiany agenta nigdy nie są usuwane.
  require_clean
  git -C "$WORKTREE" switch --quiet --detach origin/master
  if [ -z "$pr" ] && [ "$(git -C "$root" rev-list --count "origin/master..$branch")" = "0" ]; then
    git -C "$root" branch -d "$branch" >/dev/null 2>&1 || true   # pusta gałąź bez commitów
  fi
done

say "Koniec przebiegu: uruchomiono $count zadań."
