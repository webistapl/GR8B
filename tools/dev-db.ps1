<#
  Lokalna baza deweloperska Gr8B (TSK-055). Komendy: up | migrate | seed | reset | down
  Zakres jest stały i NIE zależy od zmiennych COMPOSE_PROJECT_NAME / COMPOSE_FILE: każde wywołanie Compose
  dostaje jawnie `-p gr8b-dev -f <repo>/docker-compose.yml`. Wolumen: gr8b-dev-pgdata, baza gr8b_dev, 127.0.0.1.
  Skrypt przerywa po pierwszym nieudanym poleceniu natywnym i kończy się kodem różnym od 0.
  Uruchamiaj z dowolnego miejsca; skrypt przechodzi do katalogu głównego repozytorium.
#>
param([Parameter(Mandatory)][ValidateSet('up','migrate','seed','reset','down')][string]$Command, [switch]$ConfirmReset)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$project = 'gr8b-dev'
$composeFile = Join-Path $root 'docker-compose.yml'

function Invoke-Native {
  param([Parameter(Mandatory)][string]$File, [string[]]$Arguments = @())
  & $File @Arguments
  if ($LASTEXITCODE -ne 0) { throw "Polecenie nie powiodło się (kod $LASTEXITCODE): $File $($Arguments -join ' ')" }
}
function Invoke-Compose { param([string[]]$Arguments) Invoke-Native 'docker' (@('compose', '-p', $project, '-f', $composeFile) + $Arguments) }

# Efektywny silnik Dockera: DOCKER_HOST ma pierwszeństwo, w przeciwnym razie endpoint bieżącego kontekstu (także z DOCKER_CONTEXT).
# Operacje na kontenerach i woluminach są dozwolone tylko lokalnie; zdalny lub nieustalony silnik kończy się odmową.
function Assert-LocalEngine {
  # Kolejność jak w Docker CLI: DOCKER_CONTEXT ma pierwszeństwo przed DOCKER_HOST, potem bieżący kontekst.
  if ($env:DOCKER_CONTEXT) {
    $out = & docker context inspect --format '{{.Endpoints.docker.Host}}' $env:DOCKER_CONTEXT
    if ($LASTEXITCODE -ne 0) { throw 'Nie można ustalić silnika Dockera (docker context inspect).' }
    $dockerHost = [string]($out | Select-Object -First 1)
  } elseif ($env:DOCKER_HOST) { $dockerHost = $env:DOCKER_HOST }
  else {
    $out = & docker context inspect --format '{{.Endpoints.docker.Host}}'
    if ($LASTEXITCODE -ne 0) { throw 'Nie można ustalić silnika Dockera (docker context inspect).' }
    $dockerHost = [string]($out | Select-Object -First 1)
  }
  $dockerHost = ([string]$dockerHost).Trim()
  # Pusty lub nieustalony endpoint jest odrzucany; tcp:// tylko dla dokładnego hosta localhost/127.0.0.1/[::1].
  if (-not $dockerHost) { throw 'Nie można ustalić silnika Dockera (pusty endpoint).' }
  if ($dockerHost -notmatch '^(unix|npipe)://' -and $dockerHost -notmatch '^tcp://(localhost|127\.0\.0\.1|\[::1\])(:[0-9]+)?/?$') {
    throw "Silnik Dockera jest zdalny ($dockerHost). Operacje dev-db są tylko lokalne."
  }
}

try {
  if ($Command -ne 'migrate') { Assert-LocalEngine }
  if (-not (Test-Path (Join-Path $root '.env'))) { throw 'Brak pliku .env. Skopiuj .env.example do .env i ustaw hasło.' }
  $cfg = @{}
  Get-Content (Join-Path $root '.env') | Where-Object { $_ -match '^\s*[^#=\s]+=' } | ForEach-Object { $k, $v = $_.Split('=', 2); $cfg[$k.Trim()] = $v.Trim() }
  $port = if ($cfg.GR8B_DEV_DB_PORT) { $cfg.GR8B_DEV_DB_PORT } else { '54320' }

  switch ($Command) {
    'up'   { Invoke-Compose @('up', '-d', '--wait', 'postgres') }
    'down' { Invoke-Compose @('down') }
    'migrate' {
      $cs = "Host=127.0.0.1;Port=$port;Database=gr8b_dev;Username=gr8b;Password=$($cfg.GR8B_DEV_DB_PASSWORD)"
      $env:ConnectionStrings__DefaultConnection = $cs
      $env:ConnectionStrings__AuthConnection = $cs
      Push-Location (Join-Path $root 'Gr8B')
      try {
        Invoke-Native 'dotnet' @('tool', 'restore')
        Invoke-Native 'dotnet' @('restore', 'Gr8B.csproj')
        Invoke-Native 'dotnet' @('ef', 'database', 'update', '--context', 'AuthDbContext')
        Invoke-Native 'dotnet' @('ef', 'database', 'update', '--context', 'AppDbContext')
      } finally { Pop-Location; Remove-Item Env:\ConnectionStrings__DefaultConnection, Env:\ConnectionStrings__AuthConnection -ErrorAction SilentlyContinue }
    }
    'seed' {
      # Jawne, idempotentne dane demonstracyjne dwóch spółek (DEV1, DEV2). Nie tworzy administratora ani członkostw.
      Get-Content (Join-Path $root 'tools/dev-seed-companies.sql') -Raw | & docker compose -p $project -f $composeFile exec -T postgres psql -U gr8b -d gr8b_dev -v ON_ERROR_STOP=1
      if ($LASTEXITCODE -ne 0) { throw "Seed nie powiódł się (kod $LASTEXITCODE)." }
    }
    'reset' {
      $ctx = (& docker context show) | Select-Object -First 1
      if ($LASTEXITCODE -ne 0) { throw 'Nie można ustalić kontekstu Dockera.' }
      Write-Host "Reset usunie WYŁĄCZNIE projekt Compose '$project' (plik $composeFile) i wolumen 'gr8b-dev-pgdata'; baza gr8b_dev na 127.0.0.1:$port; kontekst Dockera: $ctx."
      if (-not $ConfirmReset) { throw 'Dodaj -ConfirmReset, aby wykonać reset.' }
      Invoke-Compose @('down', '--volumes')
      Invoke-Compose @('up', '-d', '--wait', 'postgres')
    }
  }
} catch {
  [Console]::Error.WriteLine($_.Exception.Message)
  exit 1
}
