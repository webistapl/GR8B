#!/usr/bin/env bash
# Lokalna baza deweloperska Gr8B (TSK-055). Komendy: up | migrate | reset | down
# Stały zakres: projekt Compose gr8b-dev, wolumen gr8b-dev-pgdata, baza gr8b_dev na 127.0.0.1.
# Uruchamiaj z dowolnego miejsca; skrypt przechodzi do katalogu głównego repozytorium.
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f .env ] || { echo "Brak pliku .env. Skopiuj .env.example do .env i ustaw hasło." >&2; exit 1; }
set -a; . ./.env; set +a
port="${GR8B_DEV_DB_PORT:-54320}"
case "${1:-}" in
  up) docker compose up -d --wait postgres ;;
  down) docker compose down ;;
  migrate)
    cs="Host=127.0.0.1;Port=${port};Database=gr8b_dev;Username=gr8b;Password=${GR8B_DEV_DB_PASSWORD}"
    export ConnectionStrings__DefaultConnection="$cs" ConnectionStrings__AuthConnection="$cs"
    cd Gr8B
    dotnet tool restore
    dotnet restore Gr8B.csproj
    dotnet ef database update --context AuthDbContext
    dotnet ef database update --context AppDbContext ;;
  reset)
    echo "Reset usuwa WYŁĄCZNIE projekt Compose 'gr8b-dev' i wolumen 'gr8b-dev-pgdata' (baza gr8b_dev na 127.0.0.1:${port})."
    [ "${2:-}" = "--confirm-reset" ] || { echo "Dodaj --confirm-reset, aby wykonać reset." >&2; exit 1; }
    docker compose down --volumes
    docker compose up -d --wait postgres ;;
  *) echo "Użycie: tools/dev-db.sh up|migrate|reset --confirm-reset|down" >&2; exit 2 ;;
esac
