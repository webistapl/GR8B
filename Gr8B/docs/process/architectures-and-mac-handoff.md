# Architektury i przekazanie na macOS Apple Silicon (TSK-056)

Zakres: US-028. Dokument rozdziela to, co sprawdzono, od tego, czego nie sprawdzono. **Nie deklaruje testu na macOS ARM64: nie ma dowodu z Maca.**

## Status sprawdzeń

| Środowisko | Status | Dowód |
|---|---|---|
| Windows x64 (.NET SDK 10.0.405) | testy .NET sprawdzone; Docker i backup/restore na Windows niewykonane | Pełna lokalna regresja po integracji #147: 166 zaliczonych, 26 jawnie pominiętych PostgreSQL ([review z dowodami](https://github.com/webistapl/GR8B/pull/147#pullrequestreview-6320047377)). Wynik autora 125/3 dotyczył wcześniejszego stanu gałęzi, nie obecnego master. Testy skryptu dev-db na Windows PowerShell 5.1 wykonano wyłącznie na atrapach CLI; nie są testem silnika Docker. |
| Linux x64 | sprawdzone w CI | workflow `CI`: build, testy, testy PostgreSQL, job `compose smoke` |
| Obraz `postgres:17` linux/arm64 | sprawdzone w CI | job `compose smoke` kończy się błędem, jeśli manifest obrazu nie zawiera `linux/arm64` |
| Natywne zależności testów | sprawdzone statycznie | wynik budowy `Gr8B.Tests` zawiera `runtimes/osx-arm64` (SQLite); aplikacja nie ma własnych bibliotek natywnych, Npgsql jest zarządzany |
| Logiczny backup/restore (pg_dump/pg_restore) | sprawdzone w CI (Linux x64) | job `compose smoke`; Windows i macOS nie wykonane |
| macOS ARM64 | **nie sprawdzone** | brak dowodu; poniżej lista kontrolna do wykonania na Macu |

## Lista kontrolna dla dewelopera na Macu

1. Zainstaluj Docker Desktop (Apple Silicon) oraz .NET SDK zgodny z `global.json` (arm64).
2. Z katalogu głównego repozytorium: `tools/arch-check.sh`. Zapisz wynik. Oczekiwane: `arm64`, platforma obrazu zawiera `linux/arm64`.
3. `cp .env.example .env`, ustaw hasło, `tools/dev-db.sh up`, `tools/dev-db.sh migrate` (patrz [dev-environment.md](dev-environment.md)).
4. `dotnet test Gr8B.Tests/Gr8B.Tests.csproj`; zapisz liczbę zaliczonych i pominiętych. Opcjonalnie testy PostgreSQL przez profil `tests` Compose.
5. Przekaż wyniki w komentarzu do zgłoszenia TSK-056. Dopiero wtedy dokument może zmienić status macOS ARM64 na „sprawdzone”.

Nie kopiuj katalogu danych PostgreSQL między systemami i nie wymuszaj `platform: linux/amd64`, bo uruchomi to emulację zamiast natywnego obrazu.

## Certyfikaty deweloperskie HTTPS

Instrukcja, nie wynik testu. Wykonaj raz na maszynie (Windows, macOS):

```text
dotnet dev-certs https --clean
dotnet dev-certs https --trust
```

Linux: `dotnet dev-certs https` tworzy certyfikat, ale zaufanie przeglądarki i systemu zależy od dystrybucji (magazyn certyfikatów systemu, Firefox/Chrome mają własne); dodaj certyfikat do zaufanych według dokumentacji dystrybucji albo użyj profilu `http` z `launchSettings.json`. Certyfikat deweloperski jest lokalny i nie służy do staging ani produkcji (TSK-059).

## Sekrety lokalne poza Git

Konfiguracja aplikacji nie trafia do `appsettings*.json`. Wybierz jedną metodę:

User-secrets (wszystkie systemy; projekt ma `UserSecretsId`). Z katalogu `Gr8B/`:

```text
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=127.0.0.1;Port=54320;Database=gr8b_dev;Username=gr8b;Password=<hasło z .env>"
dotnet user-secrets set "ConnectionStrings:AuthConnection" "Host=127.0.0.1;Port=54320;Database=gr8b_dev;Username=gr8b;Password=<hasło z .env>"
```

Zmienne środowiskowe: PowerShell `$env:ConnectionStrings__DefaultConnection = '...'`, bash/zsh `export ConnectionStrings__DefaultConnection='...'` (to samo dla `ConnectionStrings__AuthConnection`). Hasło administratora do `--bootstrap-admin` podawaj tylko jako `Bootstrap__AdminPassword` lub user-secret, nigdy jako argument ani w pliku śledzonym (patrz [postgresql.md](postgresql.md)). Plik `.env` jest w `.gitignore`.

## Logiczny backup i odtworzenie (wyłącznie lokalna baza deweloperska)

Cel jest stały: kontener projektu `gr8b-dev`, baza `gr8b_dev`; odtworzenie trafia do osobnej bazy `gr8b_restore_check` w tej samej instancji i nie nadpisuje `gr8b_dev`. **Warunek lokalności (obowiązkowy):** sama nazwa projektu (-p gr8b-dev) ani nazwa kontekstu nie gwarantuje, że polecenia trafią do lokalnego silnika (zapisany kontekst zdalny lub DOCKER_CONTEXT mogą wskazywać inny host). Najpierw uruchom `tools/dev-db.sh up` (albo `tools/dev-db.ps1 up`): skrypt ustala efektywny silnik (`DOCKER_CONTEXT`, następnie `DOCKER_HOST`, następnie bieżący kontekst) i odmawia kodem różnym od 0, gdy nie jest lokalny. Po odmowie nie wykonuj poniższych poleceń. Z katalogu głównego repozytorium (bash; w PowerShell użyj tych samych argumentów `docker compose`):

```text
docker compose -p gr8b-dev -f docker-compose.yml exec -T postgres pg_dump -U gr8b -d gr8b_dev -Fc > gr8b_dev.dump
docker compose -p gr8b-dev -f docker-compose.yml exec -T postgres createdb -U gr8b gr8b_restore_check
docker compose -p gr8b-dev -f docker-compose.yml exec -T postgres pg_restore -U gr8b -d gr8b_restore_check --exit-on-error < gr8b_dev.dump
docker compose -p gr8b-dev -f docker-compose.yml exec -T postgres dropdb -U gr8b gr8b_restore_check
```

W PowerShell 5.1 przekierowanie `>` i `<` zmienia kodowanie lub nie działa dla danych binarnych; dla pokazanych poleceń użyj WSL/Git Bash (nie podmieniaj ich bezpośrednio na potoki interaktywnego PowerShell). Ograniczenia: plik dump zawiera dane bazy, więc nie commituj go i nie przenoś katalogu danych PostgreSQL między systemami. To nie jest backup produkcji (TSK-061). Job CI `compose smoke` wykonuje ten scenariusz (dump, odtworzenie do osobnej bazy, porównanie liczby spółek, usunięcie) na Linuxie x64; na Windows i macOS nie został wykonany.
## Ograniczenia

Dowód z Maca zbierze osoba z dostępem do tego sprzętu. Raport `arch-check` jest tylko odczytem środowiska i nie zastępuje wyniku testów. Zależności i obrazy mogą się zmienić; kolejne zmiany pakietów natywnych wymagają ponownej oceny.
