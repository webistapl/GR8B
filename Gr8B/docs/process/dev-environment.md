# Środowisko deweloperskie: Docker Compose i PostgreSQL (TSK-055)

Zakres: US-028. Środowisko nie zależy od MSSQL, LocalDB ani IIS i nie zawiera danych produkcyjnych. Dane deweloperskie dwóch spółek demonstracyjnych (DEV1, DEV2) ładuje się jawnie komendą `seed`; nie ma ich przy starcie HTTP ani w migracjach, a skrypt nie tworzy administratora, kont ani członkostw. To nie są rzeczywiste spółki.

## Wymagania

Docker z Compose v2 (Windows, Linux lub macOS Apple Silicon), .NET SDK z `global.json`. Obraz `postgres:17` jest wieloarchitekturowy, a `docker-compose.yml` nie wymusza `platform:`. Instrukcja nie deklaruje przebiegu na Apple Silicon; patrz TSK-056.

## Uruchomienie

Z katalogu głównego repozytorium (obok Gr8B.sln):

```text
copy .env.example .env      # ustaw własne hasło w .env (plik jest w .gitignore)
pwsh tools/dev-db.ps1 up
pwsh tools/dev-db.ps1 migrate
pwsh tools/dev-db.ps1 seed      # opcjonalnie: dwie spółki demonstracyjne
```

Na Linuxie i macOS: `cp .env.example .env`, `tools/dev-db.sh up`, `tools/dev-db.sh migrate`, opcjonalnie `tools/dev-db.sh seed`. Skrypty przerywają po pierwszym nieudanym poleceniu i zwracają kod różny od 0. Skrypt `migrate` stosuje jawnie `AuthDbContext`, a potem `AppDbContext` na bazie `gr8b_dev` pod `127.0.0.1` i usuwa zmienne po zakończeniu. Aplikacja używa tego samego connection stringa przez `ConnectionStrings__DefaultConnection` i `ConnectionStrings__AuthConnection` (poza Git). Pierwszego administratora tworzy osobno `--bootstrap-admin`, patrz [postgresql.md](postgresql.md).

## Testy PostgreSQL

```text
docker compose --profile tests up -d --wait postgres-test-a postgres-test-b
GR8B_POSTGRES_TEST_A='Host=127.0.0.1;Port=55432;Database=gr8b_tests;Username=postgres'
GR8B_POSTGRES_TEST_B='Host=127.0.0.1;Port=55433;Database=gr8b_tests;Username=postgres'
dotnet test Gr8B.Tests/Gr8B.Tests.csproj --filter Category=PostgreSQL
docker compose --profile tests down
```

Instancje testowe działają tylko na pętli zwrotnej, bez trwałego wolumenu i z trybem trust; nie są konfiguracją staging ani produkcji. W PowerShell ustaw zmienne przez `$env:`.

## Reset bazy deweloperskiej

`tools/dev-db.ps1 reset -ConfirmReset` (albo `tools/dev-db.sh reset --confirm-reset`) usuwa wyłącznie projekt Compose `gr8b-dev` i wolumen `gr8b-dev-pgdata`, po czym tworzy pustą bazę. Każde wywołanie Compose ma jawne `-p gr8b-dev -f <repo>/docker-compose.yml`, więc zmienne `COMPOSE_PROJECT_NAME` i `COMPOSE_FILE` nie zmieniają zakresu. Skrypt wypisuje plik, projekt, wolumen i kontekst Dockera przed wykonaniem, odmawia bez jawnego potwierdzenia i odrzuca zdalny silnik. Efektywny silnik ustalany jest w kolejności Docker CLI: `DOCKER_CONTEXT` (ma pierwszeństwo), potem `DOCKER_HOST`, a gdy ich brak, bieżący kontekst (`docker context inspect`). Dozwolone są tylko gniazdo/pipe lokalne oraz `tcp://` z dokładnym hostem `localhost`, `127.0.0.1` lub `[::1]` (nie prefiks, np. `localhost.example.invalid`); pusty lub nieustalony endpoint jest odrzucany; zdalny (np. `ssh://`, `tcp://host`) lub nieustalony silnik kończy `up`, `down`, `seed` i `reset` odmową bez wywołania Compose (`migrate` nie używa Dockera). Nie łączy się z innymi hostami ani bazami. Po resecie uruchom ponownie `migrate`.

## Weryfikacja

Testy `tools/tests/dev-db-tests.sh` sprawdzają skrypty (bash i pwsh) na atrapach CLI: stały zakres resetu przy nadpisanych `COMPOSE_*`, przerwanie po błędzie `dotnet`/`docker` z niezerowym kodem oraz odmowę na zdalnym silniku (`DOCKER_HOST`, zdalny kontekst Dockera, nieustalony silnik) i akceptację lokalnych endpointów. Job CI `compose smoke` uruchamia je, a następnie kopiuje `.env.example`, waliduje `docker-compose.yml`, uruchamia PostgreSQL z Compose, stosuje migracje obu kontekstów ładuje dane demonstracyjne dwukrotnie (idempotencja, dokładnie DEV1 i DEV2) i sprawdza obecność tabel w schematach `auth` i `erp`, a na końcu usuwa projekt wraz z wolumenem.
