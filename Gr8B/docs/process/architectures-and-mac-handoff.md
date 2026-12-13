# Architektury i przekazanie na macOS Apple Silicon (TSK-056)

Zakres: US-028. Dokument rozdziela to, co sprawdzono, od tego, czego nie sprawdzono. **Nie deklaruje testu na macOS ARM64: nie ma dowodu z Maca.**

## Status sprawdzeń

| Środowisko | Status | Dowód |
|---|---|---|
| Windows x64 (.NET SDK 10.0.405) | sprawdzone | `tools/arch-check.ps1` oraz `dotnet test Gr8B.Tests` na tym środowisku: 125 zaliczonych, 3 pominięte (testy PostgreSQL wymagają instancji; na tej gałęzi brak spółek i kontraktu wykonawcy z innych PR) |
| Linux x64 | sprawdzone w CI | workflow `CI`: build, testy, testy PostgreSQL, job `compose smoke` |
| Obraz `postgres:17` linux/arm64 | sprawdzone w CI | job `compose smoke` kończy się błędem, jeśli manifest obrazu nie zawiera `linux/arm64` |
| Natywne zależności testów | sprawdzone statycznie | wynik budowy `Gr8B.Tests` zawiera `runtimes/osx-arm64` (SQLite); aplikacja nie ma własnych bibliotek natywnych, Npgsql jest zarządzany |
| macOS ARM64 | **nie sprawdzone** | brak dowodu; poniżej lista kontrolna do wykonania na Macu |

## Lista kontrolna dla dewelopera na Macu

1. Zainstaluj Docker Desktop (Apple Silicon) oraz .NET SDK zgodny z `global.json` (arm64).
2. Z katalogu głównego repozytorium: `tools/arch-check.sh`. Zapisz wynik. Oczekiwane: `arm64`, platforma obrazu zawiera `linux/arm64`.
3. `cp .env.example .env`, ustaw hasło, `tools/dev-db.sh up`, `tools/dev-db.sh migrate` (patrz [dev-environment.md](dev-environment.md)).
4. `dotnet test Gr8B.Tests/Gr8B.Tests.csproj`; zapisz liczbę zaliczonych i pominiętych. Opcjonalnie testy PostgreSQL przez profil `tests` Compose.
5. Przekaż wyniki w komentarzu do zgłoszenia TSK-056. Dopiero wtedy dokument może zmienić status macOS ARM64 na „sprawdzone”.

Nie kopiuj katalogu danych PostgreSQL między systemami i nie wymuszaj `platform: linux/amd64`, bo uruchomi to emulację zamiast natywnego obrazu.

## Ograniczenia

Dowód z Maca zbierze osoba z dostępem do tego sprzętu. Raport `arch-check` jest tylko odczytem środowiska i nie zastępuje wyniku testów. Zależności i obrazy mogą się zmienić; kolejne zmiany pakietów natywnych wymagają ponownej oceny.
