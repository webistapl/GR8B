#!/usr/bin/env bash
# Raport architektury i narzędzi (TSK-056). Tylko odczyt; bez kontenerów, migracji i bazy.
set -uo pipefail
cd "$(dirname "$0")/.."
echo "OS: $(uname -sr)"
echo "Architektura: $(uname -m)"
echo "SDK dotnet: $(dotnet --version 2>/dev/null || echo niedostępny)"
if command -v docker >/dev/null 2>&1; then
  echo "Docker server: $(docker version --format '{{.Server.Os}}/{{.Server.Arch}}' 2>/dev/null)"
  platforms=$(docker buildx imagetools inspect postgres:17 2>/dev/null | awk '/Platform:/ {print $2}' | sort -u | paste -sd, -)
  echo "Platformy obrazu postgres:17: ${platforms}"
else
  echo "Docker: niedostępny na tym hoście"
fi
if find Gr8B.Tests/bin -type d -name osx-arm64 2>/dev/null | grep -q .; then
  echo "Natywny SQLite osx-arm64 w wyniku budowy testów: tak"
else
  echo "Natywny SQLite osx-arm64 w wyniku budowy testów: nie znaleziono (zbuduj testy: dotnet build Gr8B.Tests)"
fi
echo "Ten raport nie jest wynikiem testów. Wynik testów podaj osobno (dotnet test)."
