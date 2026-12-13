#!/usr/bin/env bash
# Testy skryptów dev-db na atrapach CLI (bez Dockera, bazy i sieci). Sprawdzają:
#  - stały zakres resetu mimo COMPOSE_PROJECT_NAME / COMPOSE_FILE,
#  - przerwanie po pierwszym błędzie polecenia natywnego i niezerowy kod wyjścia,
#  - odmowę resetu na zdalnym silniku Dockera.
# Uruchomienie: tools/tests/dev-db-tests.sh   (z pwsh, jeśli jest dostępny, sprawdza także dev-db.ps1)
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
work="$(mktemp -d)"; trap 'rm -rf "$work"; [ -n "${created_env:-}" ] && rm -f "$root/.env"' EXIT
mkdir -p "$work/bin"
cat > "$work/bin/docker" <<'EOF'
#!/usr/bin/env bash
echo "docker $*" >> "$FAKE_LOG"
if [ "${1:-}" = "context" ]; then
  if [ "${2:-}" = "inspect" ]; then
    [ -n "${FAKE_CONTEXT_FAIL:-}" ] && exit 1
    echo "${FAKE_CONTEXT_HOST-unix:///var/run/docker.sock}"; exit 0
  fi
  echo default; exit 0
fi
if [ -n "${FAKE_FAIL_MATCH:-}" ] && [[ "$*" == *"$FAKE_FAIL_MATCH"* ]]; then exit 17; fi
exit 0
EOF
cat > "$work/bin/dotnet" <<'EOF'
#!/usr/bin/env bash
echo "dotnet $*" >> "$FAKE_LOG"
if [ -n "${FAKE_FAIL_MATCH:-}" ] && [[ "$*" == *"$FAKE_FAIL_MATCH"* ]]; then exit 17; fi
exit 0
EOF
chmod +x "$work/bin/docker" "$work/bin/dotnet"
[ -f .env ] || { cp .env.example .env; created_env=1; }
failures=0
fail() { echo "FAIL: $*" >&2; failures=$((failures+1)); }

run() { # run <shell> <args...> ; zwraca kod w $code, log w $FAKE_LOG
  local shell="$1"; shift
  : > "$FAKE_LOG"
  if [ "$shell" = sh ]; then PATH="$work/bin:$PATH" "$root/tools/dev-db.sh" "$@" >"$work/out" 2>&1; code=$?
  else
    local ps=() a
    for a in "$@"; do case "$a" in --confirm-reset) ps+=(-ConfirmReset) ;; *) ps+=("$a") ;; esac; done
    PATH="$work/bin:$PATH" pwsh -NoProfile -File "$root/tools/dev-db.ps1" "${ps[@]}" >"$work/out" 2>&1; code=$?
  fi
}

shells=(sh); command -v pwsh >/dev/null 2>&1 && shells+=(ps) || echo "pwsh niedostępny: pomijam dev-db.ps1"
export FAKE_LOG="$work/log"
for s in "${shells[@]}"; do
  # 1. Zakres resetu jest stały mimo zmiennych środowiska Compose.
  FAKE_FAIL_MATCH="" COMPOSE_PROJECT_NAME=other COMPOSE_FILE=/tmp/other.yml run $s reset --confirm-reset
  [ $code -eq 0 ] || fail "[$s] reset z nadpisanymi COMPOSE_* zakończył się kodem $code"
  compose_calls=$(grep -c '^docker compose' "$FAKE_LOG" || true)
  pinned=$(grep '^docker compose' "$FAKE_LOG" | grep -c -- "-p gr8b-dev -f $root/docker-compose.yml" || true)
  [ "$compose_calls" -ge 2 ] && [ "$compose_calls" -eq "$pinned" ] || fail "[$s] wywołanie Compose bez przypiętego -p/-f: $(cat "$FAKE_LOG")"
  grep -q 'other' "$FAKE_LOG" && fail "[$s] w wywołaniach pojawił się obcy projekt/plik"
  # 2. Reset bez potwierdzenia nic nie usuwa.
  run $s reset
  { [ $code -ne 0 ] && ! grep -q 'down' "$FAKE_LOG"; } || fail "[$s] reset bez potwierdzenia wykonał operację lub zakończył się sukcesem"
  # 3. Nieudany down przerywa reset: up nie jest wywołane.
  FAKE_FAIL_MATCH="down" run $s reset --confirm-reset
  { [ $code -ne 0 ] && ! grep -q ' up ' "$FAKE_LOG"; } || fail "[$s] po nieudanym down kod=$code, log: $(cat "$FAKE_LOG")"
  # 4. Nieudany restore przerywa migrację: kolejne polecenia nie są wywołane.
  FAKE_FAIL_MATCH="restore Gr8B.csproj" run $s migrate
  { [ $code -ne 0 ] && ! grep -q 'ef database update' "$FAKE_LOG"; } || fail "[$s] po nieudanym restore kod=$code, log: $(cat "$FAKE_LOG")"
  # 5. Nieudany update AuthDbContext przerywa migrację AppDbContext.
  FAKE_FAIL_MATCH="AuthDbContext" run $s migrate
  { [ $code -ne 0 ] && ! grep -q 'AppDbContext' "$FAKE_LOG"; } || fail "[$s] po nieudanym update Auth kod=$code, log: $(cat "$FAKE_LOG")"
  # 6. Zdalny silnik Dockera: odmowa i brak wywołań Compose.
  DOCKER_HOST=tcp://example.invalid:2375 run $s reset --confirm-reset
  { [ $code -ne 0 ] && ! grep -q '^docker compose' "$FAKE_LOG"; } || fail "[$s] reset na zdalnym DOCKER_HOST nie został odrzucony"
  # 7. Zdalny zapisany kontekst (DOCKER_CONTEXT) przy pustym DOCKER_HOST: odmowa każdej operacji na kontenerach i woluminach.
  for cmd in "reset --confirm-reset" "up" "down" "seed"; do
    FAKE_CONTEXT_HOST=ssh://prod.invalid DOCKER_CONTEXT=remote-prod run $s $cmd
    { [ $code -ne 0 ] && ! grep -q '^docker compose' "$FAKE_LOG"; } || fail "[$s] '$cmd' na zdalnym kontekście nie został odrzucony: $(cat "$FAKE_LOG")"
  done
  # 8. Nieustalony silnik (docker context inspect kończy się błędem): odmowa.
  FAKE_CONTEXT_FAIL=1 run $s reset --confirm-reset
  { [ $code -ne 0 ] && ! grep -q '^docker compose' "$FAKE_LOG"; } || fail "[$s] reset przy nieustalonym silniku nie został odrzucony"
  # 9. Lokalne endpointy (gniazdo, npipe, localhost) są dozwolone; migrate nie wymaga Dockera.
  for host in unix:///var/run/docker.sock npipe:////./pipe/docker_engine tcp://localhost:2375 tcp://127.0.0.1 "tcp://[::1]:2375"; do
    FAKE_CONTEXT_HOST="$host" run $s up
    [ $code -eq 0 ] || fail "[$s] lokalny silnik '$host' został odrzucony (kod $code)"
  done
  # 10. Sprzeczne zmienne: DOCKER_CONTEXT (zdalny) ma pierwszeństwo przed lokalnym DOCKER_HOST.
  FAKE_CONTEXT_HOST=ssh://prod.invalid DOCKER_CONTEXT=remote-prod DOCKER_HOST=unix:///var/run/docker.sock run $s reset --confirm-reset
  { [ $code -ne 0 ] && ! grep -q '^docker compose' "$FAKE_LOG"; } || fail "[$s] sprzeczne DOCKER_CONTEXT/DOCKER_HOST nie zostały odrzucone"
  # 11. Pusty wynik inspect (kod 0) oraz hosty tylko z prefiksem localhost/127.0.0.1 są odrzucane.
  for host in "" tcp://localhost.example.invalid:2375 tcp://127.0.0.1.example.invalid:2375 tcp://localhostx tcp://127.0.0.10:2375; do
    for cmd in "up" "reset --confirm-reset"; do
      FAKE_CONTEXT_HOST="$host" run $s $cmd
      { [ $code -ne 0 ] && ! grep -q '^docker compose' "$FAKE_LOG"; } || fail "[$s] '$cmd' przy endpointcie '$host' nie został odrzucony: $(cat "$FAKE_LOG")"
    done
  done
  FAKE_CONTEXT_HOST=ssh://prod.invalid run $s migrate
  [ $code -eq 0 ] || fail "[$s] migrate nie powinno zależeć od silnika Dockera (kod $code)"
done
[ $failures -eq 0 ] && echo "dev-db: wszystkie testy zaliczone (${shells[*]})" || { echo "dev-db: błędy: $failures" >&2; exit 1; }
