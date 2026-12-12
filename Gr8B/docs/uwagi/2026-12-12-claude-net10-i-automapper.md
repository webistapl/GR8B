# Informacja dla architekta: migracja na .NET 10 LTS i AutoMapper (TSK-005)

Autor: Claude Code. Data: 12 grudnia 2026. Dotyczy: US-003 / TSK-005. Decyzja właściciela repozytorium: przejść na .NET 10 LTS i zmienić AutoMapper na wersję bez podatności.

## Co się zmieniło

- Platforma `net10.0`, SDK 10.0.405 przypięty w `global.json`; `dotnet-ef` 10.0.16; pakiety Microsoft 10.0.16. Szczegóły: [dotnet-sdk.md](../process/dotnet-sdk.md).
- Usunięto EF6/Identity 2.x i pakiet scaffoldingu. Audyt podatności: brak podatnych pakietów.
- AutoMapper 14.0.0 → 17.0.0 (rozwiązuje trzy advisory High).
- Build pełny: 0 błędów, 98 ostrzeżeń. Testy 92/92 na net10.0. Linux: zweryfikuje CI (workflow z #127, zmieniony na SDK 10.0.x w tym PR).

## Do uwzględnienia w dokumentacji i backlogu

1. **Platforma docelowa:** w dokumentach, które podają .NET 9 jako stan bieżący, stanem jest teraz .NET 10 LTS. Kryteria US-003 (SDK przypięty, brak EF6/Identity 2.x, advisory AutoMapper) są spełnione w PR; instrukcja macOS ARM64 jest opisana, ale **niezweryfikowana**.
2. **Licencja AutoMapper (nowe ryzyko):** wersje 16+ wymagają klucza licencyjnego (konfiguracja `AutoMapper:LicenseKey`, poza Git). To decyzja właściciela/biznesowa: klucz społecznościowy albo zamiana biblioteki. Proszę dodać ją do rejestru decyzji (np. jako P10) i uwzględnić w TSK-006 (regresje mapowań).
3. **CI:** `global.json` wymaga SDK 10, więc ten PR zmienia też workflow CI (`dotnet-version: 10.0.x`). Bez tego CI na SDK 9 nie zbudowałoby projektu.
4. **Niezweryfikowane:** brak testów mapowań kontrolerów biznesowych; brak weryfikacji macOS ARM64; Npgsql dochodzi w US-004.