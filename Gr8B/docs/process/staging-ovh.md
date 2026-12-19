# Staging Gr8B na Dockerze

Zakres [TSK-059](https://github.com/webistapl/GR8B/issues/110) i [US-034](https://github.com/webistapl/GR8B/issues/119). Staging startuje z danymi syntetycznymi. Wdrożenie na OVH wymaga wskazania VPS, domeny i operatora z dostępem. Produkcja, RPO/RTO, retencja i miejsce kopii poza VPS mają osobne warunki odbioru.

## Obraz i konfiguracja

Zbuduj obraz z czystego checkoutu, oznacz go pełnym SHA i opublikuj w wybranym rejestrze. Dla wdrożenia ustaw `GR8B_IMAGE` na referencję z digestem. Obrazy bazowe .NET, PostgreSQL oraz Caddy są przypięte do digestów wieloarchitekturowych. Przykład lokalny używa tagu obrazu i etykiety rewizji.

```sh
revision=$(git rev-parse HEAD)
docker build --build-arg "GR8B_REVISION=$revision" --tag "gr8b-staging:$revision" .
```

Przygotuj konfigurację poza checkoutem, w katalogu dostępnym tylko operatorowi. Compose wymaga obsługi `env_file.format: raw`. Poniższe nazwy to parametry, wartości przechowuj w plikach operatora.

| Parametr | Wartość do dostarczenia |
|---|---|
| `GR8B_IMAGE` | Obraz aplikacji powiązany z SHA. |
| `GR8B_SITE_ADDRESS` | Domena stagingu, kierująca na VPS. Do lokalnej próby użyj `https://localhost` i `GR8B_TLS_DIRECTIVE=tls internal`. |
| `GR8B_APP_ENV_FILE` | Plik z `ConnectionStrings__DefaultConnection` i `ConnectionStrings__AuthConnection` wskazującymi `Host=db;Database=gr8b_staging;Username=gr8b_runtime` z hasłem z pliku roli aplikacji. Opcjonalny klucz licencyjny też pochodzi z zewnętrznej konfiguracji. |
| `GR8B_PROXY_ENV_FILE` | Plik z `GR8B_PROXY_USER` i `GR8B_PROXY_PASSWORD_HASH`. Hash bcrypt wygeneruj przez `caddy hash-password`, podając hasło na stdin. |
| `GR8B_DB_ADMIN_PASSWORD_FILE`, `GR8B_DB_APP_PASSWORD_FILE` | Dwa osobne pliki z losowymi hasłami. Plik roli aplikacji musi być czytelny dla użytkownika postgres wewnątrz kontenera podczas pierwszej inicjalizacji. Ogranicz dostęp do katalogu nadrzędnego na hoście. |
| Opcjonalne porty i sieć | `GR8B_BIND_ADDRESS`, `GR8B_HTTP_PORT`, `GR8B_HTTPS_PORT`. W przypadku kolizji sieci ustaw razem `GR8B_FRONTEND_SUBNET` i `GR8B_PROXY_IP`. |

Pliki środowiska aplikacji i proxy powinny mieć ograniczony dostęp na hoście. Caddy jest jedyną opublikowaną usługą. Sieć bazy jest wewnętrzna. Aplikacja przyjmuje nagłówki przekazane przez adres Caddy. Trwałe wolumeny przechowują bazę, klucze Data Protection i stan TLS. Ochrona kluczy w spoczynku i kopie poza VPS należą do konfiguracji środowiska i backupu. Dostęp do Dockera daje dostęp do konfiguracji kontenerów.

## Pierwsze uruchomienie

Uruchamiaj polecenia z katalogu głównego repozytorium po ustawieniu zmiennych i zweryfikowaniu kontekstu Dockera. Wybierz nazwę projektu wyłącznie dla stagingu. W przykładach `artifacts/migrations` zawiera oba skrypty wygenerowane przez CI **z tego samego SHA co obraz**.

```sh
docker compose -p gr8b-staging -f deploy/staging/compose.yml config --quiet
docker compose -p gr8b-staging -f deploy/staging/compose.yml up -d --wait db
docker compose -p gr8b-staging -f deploy/staging/compose.yml exec -T db psql -X -v ON_ERROR_STOP=1 -U postgres -d gr8b_staging < artifacts/migrations/auth.sql
docker compose -p gr8b-staging -f deploy/staging/compose.yml exec -T db psql -X -v ON_ERROR_STOP=1 -U postgres -d gr8b_staging < artifacts/migrations/erp.sql
docker compose -p gr8b-staging -f deploy/staging/compose.yml exec -T db psql -X -v ON_ERROR_STOP=1 -U postgres -d gr8b_staging -c 'REVOKE INSERT, UPDATE, DELETE ON auth."__EFMigrationsHistory", erp."__EFMigrationsHistory" FROM gr8b_runtime'
docker compose -p gr8b-staging -f deploy/staging/compose.yml up -d --wait
```

Rolę aplikacji tworzy inicjalizacja **nowego** wolumenu. Rola może wykonywać operacje na danych, a DDL i historia migracji pozostają po stronie kontrolowanego etapu operatora. Aplikacja nie uruchamia migracji. Endpoint `/health/ready` zwraca 200 dopiero wtedy, gdy historia migracji w schematach `auth` i `erp` jest dokładnie zgodna z migracjami wbudowanymi w obraz, a rola aplikacji ma dostęp do podstawowych tabel obu schematów. Brak migracji obrazu w bazie (stara lub częściowo zaktualizowana baza) oraz migracja nieznana obrazowi (baza nowsza niż obraz, np. po powrocie do starszego obrazu) dają odpowiedź 503. Kontrola tylko odczytuje historię, bez DDL. Kontener aplikacji nie przechodzi wtedy w stan healthy, więc Compose nie uruchamia proxy. Przyczyna jest w logu aplikacji. Naprawa polega na zastosowaniu skryptów z tego samego SHA co obraz albo na powrocie do obrazu zgodnego ze schematem.

Pierwszego administratora twórz jawną komendą z [instrukcji PostgreSQL](postgresql.md). W Compose użyj `run --rm -e Bootstrap__Enabled -e Bootstrap__AdminUserName -e Bootstrap__AdminEmail -e Bootstrap__AdminPassword app --bootstrap-admin`. Eksportuj te zmienne tylko na czas komendy, bez wartości w argumentach i bez ich zapisywania w stałej konfiguracji. Dane dwóch demonstracyjnych spółek można dodać jawnie przez `tools/dev-seed-companies.sql`.

## Aktualizacja i powrót

Zapisz wersję obrazu, stan migracji i punkt odtworzenia. Przed niezgodną zmianą blokuj zapisy na czas migracji i próby. Uruchom skrypty z nowej wersji, sprawdź ich wynik, uruchom obraz i potwierdź gotowość, dostęp przez TLS oraz próbkę procesu. Po błędzie poprzedni obraz można przywrócić wyłącznie po potwierdzeniu zgodności schematu. Przy niezgodności odtwórz kopię do oddzielnego środowiska i ustal los zapisów wykonanych po kopii przed przełączeniem. Pełny pipeline i próba powrotu należą do [TSK-060](https://github.com/webistapl/GR8B/issues/111).

## Backup i dowód odbioru

W próbie odtworzenia zachowaj oddzielnie dump PostgreSQL, klucze Data Protection i pliki potrzebne konkretnej wersji aplikacji. Wykonaj odtworzenie do świeżej, izolowanej instancji, porównaj migracje i dane oraz sprawdź logowanie i gotowość aplikacji. Kopia na tym samym hoście dowodzi odtwarzalności, a odbiór kopii poza VPS nadal wymaga uzgodnionego miejsca, szyfrowania, retencji, alertów i RPO/RTO. Dotyczy [TSK-061](https://github.com/webistapl/GR8B/issues/112) oraz [TSK-062](https://github.com/webistapl/GR8B/issues/113).

W lokalnej próbie utwórz drugi projekt Compose, z inną podsiecią, innym adresem proxy, wolnymi portami i własnymi wolumenami. Zmienne konfiguracyjne źródła i celu muszą wskazywać właściwe środowiska. W poleceniach poniżej `source_stack` i `restore_stack` oznaczają polecenia Compose z odrębnymi opcjami `-p`, plikami konfiguracji i portami. Zapis dumpa oraz kluczy wykonuj w chronionym katalogu poza repozytorium.

```sh
source_stack exec -T db pg_dump -U postgres -d gr8b_staging -Fc > "$BACKUP_DIR/database.dump"
source_stack exec -T app tar -c -C /var/lib/gr8b/keys . > "$BACKUP_DIR/keys.tar"
restore_stack up -d --wait db
restore_stack exec -T db pg_restore -U postgres -d gr8b_staging --exit-on-error --clean --if-exists --schema auth --schema erp < "$BACKUP_DIR/database.dump"
restore_stack run --rm --no-deps -T --entrypoint tar app -x -C /var/lib/gr8b/keys < "$BACKUP_DIR/keys.tar"
restore_stack up -d --wait
```

Przed poleceniem `pg_restore --clean` potwierdź, że cel to świeża jednorazowa instancja. Wymaga ona zainicjalizowanych ról; dump nie przenosi ról globalnych. Porównaj liczbę migracji w obu schematach, próbkę danych i sumę kontrolną kluczy. Sprawdź odmowę bez autoryzacji reverse proxy, gotowość oraz logowanie aplikacji przez HTTPS. W razie pomiaru RTO wlicz także dostęp do kopii, przygotowanie infrastruktury, odtworzenie i odbiór.

### Wynik próby lokalnej

17 grudnia 2026, macOS Apple Silicon, .NET SDK 10.0.405, PostgreSQL 17. Dwa nowe projekty Docker, dane syntetyczne. Sprawdzono cztery przypięte manifesty pod kątem `linux/amd64` i `linux/arm64`; uruchomiony obraz aplikacji był ARM64.

- W źródle i po odtworzeniu zweryfikowano lokalny certyfikat Caddy bez pomijania walidacji TLS. Bez autoryzacji odpowiedź wynosiła 401, z autoryzacją gotowość 200. Logowanie aplikacji zwracało przekierowanie i cookie Identity.
- PostgreSQL nie miał opublikowanego portu. Rola aplikacji nie miała uprawnień superuser, tworzenia baz, ról ani obiektów w schemacie ERP; nie mogła zmieniać historii migracji.
- Odtworzenie kontenerów zachowało dane oraz sumę kontrolną pliku kluczy. Drugi projekt odtworzył tę samą kopię bazy i kluczy, jedną migrację auth, dziewięć ERP, jedno konto testowe i spółki DEV1 oraz DEV2.
- Od początku lokalnego dumpa do zaliczonej próby HTTP w drugim projekcie minęło 18 sekund. Pomiar dotyczy małej bazy syntetycznej na tym samym hoście. Nie stanowi RTO dla OVH ani dowodu kopii poza VPS. Alerty operacyjne pozostają do sprawdzenia w środowisku docelowym.

### Próba gotowości ze starą bazą

19 grudnia 2026, macOS Apple Silicon, obraz zbudowany lokalnie z gałęzi po dołączeniu aktualnego mastera (1 migracja auth, 31 ERP). Jednorazowy projekt Compose, dane syntetyczne.

- Baza po skryptach auth i ERP bez ostatniej migracji: `/health/ready` zwracało 503, kontener aplikacji pozostawał w stanie `starting`, a proxy nie wystartowało. Log aplikacji wskazywał brakującą migrację.
- Po wykonaniu przez operatora brakującego skryptu ERP: 200, wszystkie usługi healthy, przez proxy 401 bez autoryzacji i 200 z autoryzacją.
- Wpis w historii ERP nieznany obrazowi: 503 z odpowiednim komunikatem w logu, a po jego usunięciu ponownie 200.
- Rola `gr8b_runtime` nie mogła zmienić historii migracji (`permission denied`).
