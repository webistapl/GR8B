# Gr8B — SDK .NET i zależności platformy

Status: TSK-005 (US-003). Platforma w repozytorium: **net9.0**; docelowa linia .NET 10 LTS wymaga SDK 10 i jest osobnym krokiem US-003 (patrz „Ograniczenia”).

## Przypięty SDK

`global.json` w katalogu głównym: SDK `9.0.203`, `rollForward: latestFeature` (dopuszcza nowsze pasma funkcji 9.0.x, np. na CI). Narzędzia lokalne (`Gr8B/.config/dotnet-tools.json`): `dotnet-ef 9.0.6`, zgodnie z pakietami EF Core 9.0.6.

Odtworzenie narzędzi: w katalogu `Gr8B/` wykonaj `dotnet tool restore`, następnie `dotnet ef --version`.

## Instalacja SDK (instrukcja; wynik dla platformy deklaruje się dopiero po rzeczywistym wykonaniu)

- **Windows:** `winget install Microsoft.DotNet.SDK.9` (albo instalator z dotnet.microsoft.com). Sprawdź: `dotnet --list-sdks`.
- **macOS ARM64:** instalator „.NET SDK Arm64” z dotnet.microsoft.com lub `brew install --cask dotnet-sdk`. Nie weryfikowano w tym repozytorium.
- **Linux:** pakiety dystrybucji lub `dotnet-install.sh --channel 9.0`. Build Linux jest weryfikowany przez CI (workflow `CI`, `ubuntu-latest`).
- **.NET 10 LTS (docelowo):** po zainstalowaniu SDK 10 zmień `TargetFramework` projektów, wersję w `global.json`, pakiety `Microsoft.*` do linii 10.x i `dotnet-ef`. Pakiet `Npgsql.EntityFrameworkCore.PostgreSQL` dochodzi w US-004.

## Zmiany zależności (TSK-005)

- Usunięto `Microsoft.AspNet.Identity.EntityFramework 2.2.4` (ciągnął EF6, `System.Data.Entity` i Identity 2.x dla .NET Framework). Usunięto `using System.Data.Entity` (HomeController) i `using Microsoft.AspNet.Identity` (InventTablesController, UserController). Restore nie zgłasza już ostrzeżeń NU1701.
- Usunięto `Microsoft.VisualStudio.Web.CodeGeneration.Design` (narzędzie scaffoldingu, nie używane w runtime); zniknęły przezeń zgłoszone podatności `Microsoft.Build` i `NuGet.*`.
- Dodano jawne `System.Security.Cryptography.Pkcs 9.0.23` (poprawka podatności pakietu przechodniego 9.0.4).

## Audyt podatności (`dotnet list Gr8B/Gr8B.csproj package --vulnerable --include-transitive`)

Pozostaje **AutoMapper 14.0.0** (GHSA-rvv3-g6hj-g44x, GHSA-gpwp-5797-mjff, GHSA-6vhm-j9h7-f9gh; High). Poprawione wersje (16.x/17.x) wymagają zmiany głównej wersji i licencji komercyjnej/klucza licencyjnego, a mapowania są używane w 8 kontrolerach. **Wymaga decyzji właściciela** (zakup/klucz licencji, zamiana na inną bibliotekę lub ręczne mapowanie); TSK-006 weryfikuje regresje mapowań.

## Baza ostrzeżeń builda

Komenda: `dotnet build Gr8B.sln --no-incremental` (SDK 9.0.203, pełny build, nie przyrostowy). Wynik: 0 błędów, **107 unikalnych ostrzeżeń** — głównie CS8618 (38), CS8602 (32), NU1903 (6; AutoMapper), CS8629 (6), CS1998 (4), CS8601 (4). SHA bazy pomiaru jest w opisie PR. Testy: `dotnet test Gr8B.Tests` 35/35.