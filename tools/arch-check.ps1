<#
  Raport architektury i narzędzi (TSK-056). Tylko odczyt: nie uruchamia kontenerów ani migracji i nie łączy się z bazą.
  Uruchom z katalogu głównego repozytorium: pwsh tools/arch-check.ps1
#>
$ErrorActionPreference = 'Continue'
Set-Location (Split-Path $PSScriptRoot -Parent)
"OS: $([Runtime.InteropServices.RuntimeInformation]::OSDescription)"
"Architektura OS / procesu: $([Runtime.InteropServices.RuntimeInformation]::OSArchitecture) / $([Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture)"
"SDK dotnet: $(dotnet --version)"
if (Get-Command docker -ErrorAction SilentlyContinue) {
  "Docker server: $(docker version --format '{{.Server.Os}}/{{.Server.Arch}}' 2>$null)"
  $m = docker buildx imagetools inspect postgres:17 2>$null
  "Platformy obrazu postgres:17: " + (($m | Select-String 'Platform:' | ForEach-Object { $_.Line.Trim().Split()[-1] } | Sort-Object -Unique) -join ', ')
} else { 'Docker: niedostępny na tym hoście' }
$native = Get-ChildItem Gr8B.Tests\bin -Recurse -Directory -Filter 'osx-arm64' -ErrorAction SilentlyContinue | Select-Object -First 1
"Natywny SQLite osx-arm64 w wyniku budowy testów: " + $(if ($native) { 'tak' } else { 'nie znaleziono (zbuduj testy: dotnet build Gr8B.Tests)' })
'Ten raport nie jest wynikiem testów. Wynik testów podaj osobno (dotnet test).'
