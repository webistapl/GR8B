<#
  Lokalna baza deweloperska Gr8B (TSK-055). Komendy: up | migrate | reset | down
  Zakres jest stały: projekt Compose `gr8b-dev`, kontener `postgres`, wolumen `gr8b-dev-pgdata`, baza `gr8b_dev`
  na 127.0.0.1. Skrypt nie łączy się z żadnym innym hostem ani bazą.
  Uruchamiaj z katalogu głównego repozytorium (obok Gr8B.sln).
#>
param([Parameter(Mandatory)][ValidateSet('up','migrate','reset','down')][string]$Command, [switch]$ConfirmReset)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
if (-not (Test-Path .env)) { throw 'Brak pliku .env. Skopiuj .env.example do .env i ustaw hasło.' }
$cfg = @{}
Get-Content .env | Where-Object { $_ -match '^\s*[^#=\s]+=' } | ForEach-Object { $k,$v = $_.Split('=',2); $cfg[$k.Trim()] = $v.Trim() }
$port = if ($cfg.GR8B_DEV_DB_PORT) { $cfg.GR8B_DEV_DB_PORT } else { '54320' }
switch ($Command) {
  'up'      { docker compose up -d --wait postgres }
  'down'    { docker compose down }
  'migrate' {
    $cs = "Host=127.0.0.1;Port=$port;Database=gr8b_dev;Username=gr8b;Password=$($cfg.GR8B_DEV_DB_PASSWORD)"
    $env:ConnectionStrings__DefaultConnection = $cs
    $env:ConnectionStrings__AuthConnection = $cs
    Push-Location Gr8B
    try {
      dotnet tool restore
      dotnet restore Gr8B.csproj
      dotnet ef database update --context AuthDbContext
      dotnet ef database update --context AppDbContext
    } finally { Pop-Location; Remove-Item Env:\ConnectionStrings__DefaultConnection, Env:\ConnectionStrings__AuthConnection -ErrorAction SilentlyContinue }
  }
  'reset'   {
    Write-Host "Reset usuwa WYŁĄCZNIE projekt Compose 'gr8b-dev' i wolumen 'gr8b-dev-pgdata' (baza gr8b_dev na 127.0.0.1:$port)."
    if (-not $ConfirmReset) { throw 'Dodaj -ConfirmReset, aby wykonać reset.' }
    docker compose down --volumes
    docker compose up -d --wait postgres
  }
}
