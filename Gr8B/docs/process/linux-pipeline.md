# Pipeline Linux i testy integracyjne (TSK-057)

Zakres: US-029. Workflow `.github/workflows/ci.yml` działa na `ubuntu-latest`, bez sekretów i bez bazy użytkownika; wszystkie bazy są jednorazowe.

| Job | Co sprawdza | Artefakt |
|---|---|---|
| `restore, build, test` | restore, build Release, testy HTTP/jednostkowe na SQLite in-memory | `test-results-unit` (trx) |
| `PostgreSQL migrations (two isolated instances)` | testy `Category=PostgreSQL` na dwóch kontenerach `postgres:17` | `test-results-postgresql` (trx) |
| `migration scripts` | idempotentne skrypty SQL obu kontekstów z metadanych migracji (bez połączenia z bazą) | `migration-scripts` (`auth.sql`, `erp.sql`) |
| `compose smoke` | testy skryptów dev-db na atrapach CLI, Compose PostgreSQL, migracje przez `tools/dev-db.sh`, dane demonstracyjne dwóch spółek, tabele w `auth` i `erp`, logiczny backup/restore, manifest ARM64 | brak |

Przy zmianie schematu reviewer ma więc migrację, skrypt (artefakt jobu `migration scripts`) i wynik odtworzenia od pustej bazy (job PostgreSQL oraz `compose smoke`). Zadania są niezależne od lokalnej bazy użytkownika: connection stringi w workflow wskazują wyłącznie kontenery runnera lub nieistniejący port, używany tylko do wczytania metadanych.

Wymagane checki w ruleset `master` są aktywne zgodnie z TSK-058 po udanych przebiegach (patrz [branch-policy.md](branch-policy.md)); nazwy jobów powyżej są stabilnym kontraktem.

Sprawdzenie manifestu linux/arm64 obrazu postgres:17 i backup/restore pochodzą z TSK-056 (#140); połączony job `compose smoke` wykonuje je razem z pozostałymi sprawdzeniami.
