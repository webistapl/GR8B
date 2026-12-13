# Środowisko deweloperskie: Docker Compose i PostgreSQL (TSK-055)

Zakres: US-028. Środowisko nie zależy od MSSQL, LocalDB ani IIS i nie zawiera danych produkcyjnych. Dane startowe dwóch spółek pojawią się dopiero po scaleniu TSK-009 (spółki) i zatwierdzeniu zestawu danych; ten dokument nie tworzy kont ani spółek.

## Wymagania

Docker z Compose v2 (Windows, Linux lub macOS Apple Silicon), .NET SDK z `global.json`. Obraz `postgres:17` jest wieloarchitekturowy, a `docker-compose.yml` nie wymusza `platform:`. Instrukcja nie deklaruje przebiegu na Apple Silicon; patrz TSK-056.

## Uruchomienie

Z katalogu głównego repozytorium (obok Gr8B.sln):

```text
copy .env.example .env      # ustaw własne hasło w .env (plik jest w .gitignore)
pwsh tools/dev-db.ps1 up
pwsh tools/dev-db.ps1 migrate
```

Na Linuxie i macOS: `cp .env.example .env`, `tools/dev-db.sh up`, `tools/dev-db.sh migrate`. Skrypt `migrate` stosuje jawnie `AuthDbContext`, a potem `AppDbContext` na bazie `gr8b_dev` pod `127.0.0.1` i usuwa zmienne po zakończeniu. Aplikacja używa tego samego connection stringa przez `ConnectionStrings__DefaultConnection` i `ConnectionStrings__AuthConnection` (poza Git). Pierwszego administratora tworzy osobno `--bootstrap-admin`, patrz [postgresql.md](postgresql.md).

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

`tools/dev-db.ps1 reset -ConfirmReset` (albo `tools/dev-db.sh reset --confirm-reset`) usuwa wyłącznie projekt Compose `gr8b-dev` i wolumen `gr8b-dev-pgdata`, po czym tworzy pustą bazę. Skrypt wypisuje zakres przed wykonaniem i odmawia bez jawnego potwierdzenia. Nie łączy się z innymi hostami ani bazami. Po resecie uruchom ponownie `migrate`.

## Weryfikacja

Job CI `compose smoke` kopiuje `.env.example`, waliduje `docker-compose.yml`, uruchamia PostgreSQL z Compose, stosuje migracje obu kontekstów oraz sprawdza obecność tabel w schematach `auth` i `erp`, a na końcu usuwa projekt wraz z wolumenem.
