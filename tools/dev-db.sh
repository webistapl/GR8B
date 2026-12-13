#!/usr/bin/env bash
# Lokalna baza deweloperska Gr8B (TSK-055). Komendy: up | migrate | seed | reset --confirm-reset | down
# Zakres jest stały i NIE zależy od COMPOSE_PROJECT_NAME / COMPOSE_FILE: każde wywołanie Compose dostaje jawnie
# -p gr8b-dev -f <repo>/docker-compose.yml. Wolumen gr8b-dev-pgdata, baza gr8b_dev na 127.0.0.1.
# Skrypt przerywa po pierwszym błędzie (set -e) i kończy się kodem różnym od 0.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
project="gr8b-dev"
composefile="$root/docker-compose.yml"
compose() { docker compose -p "$project" -f "$composefile" "$@"; }
[ -f .env ] || { echo "Brak pliku .env. Skopiuj .env.example do .env i ustaw hasło." >&2; exit 1; }
set -a; . ./.env; set +a
port="${GR8B_DEV_DB_PORT:-54320}"
# Efektywny silnik Dockera: DOCKER_HOST ma pierwszeństwo, w przeciwnym razie endpoint bieżącego kontekstu (także z DOCKER_CONTEXT).
# Operacje na kontenerach i woluminach są dozwolone tylko lokalnie; zdalny lub nieustalony silnik kończy się odmową.
require_local_engine() {
  local host
  if [ -n "${DOCKER_HOST:-}" ]; then host="$DOCKER_HOST"
  else host="$(docker context inspect --format '{{.Endpoints.docker.Host}}' 2>/dev/null)" || { echo "Nie można ustalić silnika Dockera (docker context inspect)." >&2; exit 1; }
  fi
  case "$host" in
    ""|unix://*|npipe://*|tcp://localhost*|tcp://127.0.0.1*|"tcp://[::1]"*) ;;
    *) echo "Silnik Dockera jest zdalny (${host}). Operacje dev-db są tylko lokalne." >&2; exit 1 ;;
  esac
}
case "${1:-}" in up|down|seed|reset) require_local_engine ;; esac
case "${1:-}" in
  up) compose up -d --wait postgres ;;
  down) compose down ;;
  migrate)
    cs="Host=127.0.0.1;Port=${port};Database=gr8b_dev;Username=gr8b;Password=${GR8B_DEV_DB_PASSWORD}"
    export ConnectionStrings__DefaultConnection="$cs" ConnectionStrings__AuthConnection="$cs"
    cd Gr8B
    dotnet tool restore
    dotnet restore Gr8B.csproj
    dotnet ef database update --context AuthDbContext
    dotnet ef database update --context AppDbContext ;;
  seed)
    # Jawne, idempotentne dane demonstracyjne dwóch spółek (DEV1, DEV2). Nie tworzy administratora ani członkostw.
    compose exec -T postgres psql -U gr8b -d gr8b_dev -v ON_ERROR_STOP=1 < tools/dev-seed-companies.sql ;;
  reset)
    ctx="$(docker context show)"
    echo "Reset usunie WYŁĄCZNIE projekt Compose '${project}' (plik ${composefile}) i wolumen 'gr8b-dev-pgdata'; baza gr8b_dev na 127.0.0.1:${port}; kontekst Dockera: ${ctx}."
    [ "${2:-}" = "--confirm-reset" ] || { echo "Dodaj --confirm-reset, aby wykonać reset." >&2; exit 1; }
    compose down --volumes
    compose up -d --wait postgres ;;
  *) echo "Użycie: tools/dev-db.sh up|migrate|seed|reset --confirm-reset|down" >&2; exit 2 ;;
esac
