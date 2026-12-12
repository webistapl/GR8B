# Gr8B — SDK .NET i zależności platformy

Status: TSK-005 (US-003), wykonane z decyzją właściciela z 12 grudnia 2026: **przejście na .NET 10 LTS** oraz usunięcie podatności AutoMapper. Platforma: **net10.0**, SDK **10.0.405**.

## Przypięty SDK

`global.json` w katalogu głównym: SDK `10.0.405`, `rollForward: latestFeature` (dopuszcza nowsze pasma funkcji 10.0.x, np. na CI). Narzędzia lokalne (`Gr8B/.config/dotnet-tools.json`): `dotnet-ef 10.0.16`, zgodnie z pakietami EF Core 10.0.16.

Odtworzenie narzędzi: w katalogu `Gr8B/` wykonaj `dotnet tool restore`, następnie `dotnet ef --version`.

## Instalacja SDK (wynik dla platformy deklaruje się dopiero po rzeczywistym wykonaniu)

- **Windows (wykonane i zweryfikowane na maszynie programisty):** `winget install --id Microsoft.DotNet.SDK.10 --source winget`; sprawdź `dotnet --list-sdks`. Po instalacji może być wymagane ponowne uruchomienie sesji/komputera.
- **macOS ARM64:** instalator „.NET SDK Arm64” (dotnet.microsoft.com) lub `brew install --cask dotnet-sdk`. **Nie weryfikowano** w tym repozytorium.
- **Linux:** pakiety dystrybucji lub `dotnet-install.sh --channel 10.0`. Build Linux weryfikuje CI (workflow `CI`, `ubuntu-latest`).

## Zmiany zależności (TSK-005)

- Platforma: `net9.0` → `net10.0` (aplikacja i `Gr8B.Tests`). Pakiety `Microsoft.*` (EF Core, Identity EF, Proxies, InMemory, SqlServer, Design, Tools, Diagnostics.EntityFrameworkCore, Mvc.Testing, Sqlite) → **10.0.16**. Usunięto jawne `Microsoft.Extensions.Caching.Memory` i `Microsoft.Extensions.Configuration` (należą do platformy, ostrzeżenie NU1510). `Microsoft.Data.SqlClient` 6.1.8 i `Newtonsoft.Json` 13.0.4 (wymuszone przez EF Core 10).
- Usunięto `Microsoft.AspNet.Identity.EntityFramework 2.2.4` (EF6, `System.Data.Entity`, Identity 2.x dla .NET Framework) oraz powiązane `using`. Restore nie zgłasza ostrzeżeń NU1701.
- Usunięto `Microsoft.VisualStudio.Web.CodeGeneration.Design` (scaffolding, nie używany w runtime; źródło podatności `Microsoft.Build`, `NuGet.*`).
- **AutoMapper 14.0.0 → 17.0.0** (poprawia GHSA-rvv3-g6hj-g44x, GHSA-gpwp-5797-mjff, GHSA-6vhm-j9h7-f9gh). Rejestracja w `Program.cs` zmieniona na `AddAutoMapper(cfg => ...)` (stary przeciążony wariant z `Type` nie istnieje).
- Serilog 9.x, X.PagedList, NLog i pakiety UI bez zmian (poza zakresem; masowa aktualizacja bibliotek UI jest wykluczona).

## Licencja AutoMapper — wymaga decyzji właściciela

AutoMapper od wersji 16 jest produktem z licencją komercyjną/społecznościową i oczekuje klucza licencyjnego. Aplikacja czyta go z konfiguracji `AutoMapper:LicenseKey` (poza Git: user-secrets lub zmienna `AutoMapper__LicenseKey`). Bez klucza biblioteka ostrzega w logu przy starcie. Do ustalenia: czy właściciel spełnia warunki licencji społecznościowej/uzyskał klucz, czy zastępujemy bibliotekę (np. ręczne mapowania). Weryfikacja zachowania mapowań: TSK-006. Testy HTTP w CI nie ćwiczą mapowań kontrolerów biznesowych.

## Audyt podatności

`dotnet list Gr8B/Gr8B.csproj package --vulnerable --include-transitive`: **brak podatnych pakietów** (stan z 12 grudnia 2026, źródła nuget.org).

## Baza ostrzeżeń builda

Komenda: `dotnet build Gr8B.sln --no-incremental` (SDK 10.0.405, pełny build, nie przyrostowy). Wynik: 0 błędów, **98 unikalnych ostrzeżeń** — głównie CS8618 (38), CS8602 (32), CS8629 (7), CS8601 (4). SHA bazy pomiaru jest w opisie PR. Testy: `dotnet test Gr8B.Tests` 92/92 na net10.0 (SQLite in-memory).
## Regresje mapowań AutoMapper (TSK-006)

`Gr8B.Tests/MappingTests.cs` (bez bazy i sieci) sprawdza wszystkie 10 map z `MappingProfile` na AutoMapper 17: rejestrację map, przenoszenie właściwości skalarnych o tej samej nazwie i typie w obu kierunkach, reguły szczegółowe (`CustTable.CustomerType` null → pusty obiekt, nazwy `ProjTable` z identyfikatorów lub null, pola ignorowane), mapowanie w miejscu (`ProjTablesController.Edit`) oraz `ProjectTo` na `IQueryable`. `AssertConfigurationIsValid` zgłasza niezmapowane właściwości — wyłącznie kolekcje nawigacyjne encji i listy opcji (dropdowny) wypełniane w kontrolerach; stan zastany, nie regresja.

Znana niezgodność typów (poza zakresem): `ProjTableVM.CurrencyCode` jest `string?`, a `ProjTable.CurrencyCode` jest `long?`; wartość nienumeryczna (np. „PLN”) powoduje `AutoMapperMappingException`. Test utrwala to zachowanie; rozstrzygnięcie należy do modelu walutowego.