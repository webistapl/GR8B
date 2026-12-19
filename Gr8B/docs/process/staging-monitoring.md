# Kontrola stagingu i kopii zapasowej

Dotyczy [TSK-062](https://github.com/webistapl/GR8B/issues/113) i uzupełnia [procedurę odtworzenia](staging-ovh.md). Skrypt odczytuje stan stagingu i nie modyfikuje bazy ani kopii. Harmonogram, odbiorcę alertów i progi zatwierdza operator w ramach [TSK-061](https://github.com/webistapl/GR8B/issues/112).

## Konfiguracja operatora

| Zmienna | Wymagana wartość |
|---|---|
| `GR8B_MONITOR_HEALTH_URL` | Adres HTTPS do `/health/ready` przez stagingowe proxy. |
| `GR8B_MONITOR_CURL_CONFIG` | Bezwzględna ścieżka do prywatnego pliku konfiguracji curl z danymi uwierzytelnienia i opcjonalnym `cacert` dla wewnętrznego CA. |
| `GR8B_MONITOR_DISK_PATH` | Bezwzględna ścieżka na systemie plików używanym przez dane albo kopie. Przy osobnych systemach plików uruchom odrębne kontrole. |
| `GR8B_MONITOR_MIN_FREE_KIB` | Minimalna liczba wolnych KiB, dobrana do rozmiaru kopii, tempa wzrostu i czasu reakcji operatora. |
| `GR8B_MONITOR_BACKUP_MARKER` | Bezwzględna ścieżka do pliku zawierającego sekundę Unix ostatniej potwierdzonej kopii, zakończoną nową linią. |
| `GR8B_MONITOR_MAX_BACKUP_AGE_SECONDS` | Maksymalny wiek potwierdzonej kopii, uzgodniony z RPO, harmonogramem i czasem przesyłania. |

Plik curl poza repozytorium i dostępny wyłącznie dla tożsamości monitora. Skrypt nie loguje adresów, nazw plików ani treści odpowiedzi. Każde wywołanie ma znacznik czasu UTC i `run_id`. Dla błędu schematu aplikacji skoreluj zdarzenie ze stdout usługi aplikacji według czasu. Sprawdzanie TLS jest obowiązkowe, a odpowiedzi przekierowujące nie są uznawane za gotowość.

Proces kopii aktualizuje znacznik atomowo dopiero po wysłaniu kopii poza VPS i potwierdzeniu integralności na odbiorcy. Błąd zostawia poprzedni znacznik. Jeżeli backend zewnętrzny umożliwia niezależny odczyt stanu, monitoruj też istnienie i spójność kopii z oddzielnego hosta.

## Uruchomienie i alerty

```sh
tools/staging-monitor.sh
tools/tests/staging-monitor-tests.sh
```

Harmonogram uruchamia skrypt i przekazuje wynik do kanału operatora. Kod 0 oznacza poprawne trzy sprawdzenia, kod 1 oznacza alert z opisem na stdout, kod 2 oznacza błąd konfiguracji monitora. Konfiguracja powiadomień ma obejmować również brak kolejnego uruchomienia, na przykład przez odrębny monitor zewnętrzny. Samo logowanie na VPS nie wykryje utraty VPS.

Sprawdzenie alertów na docelowym stagingu obejmuje niedostępność aplikacji, zbyt wysoki próg wolnego miejsca, przeterminowany znacznik oraz powrót do stanu poprawnego. Próg testowy pozwala sprawdzić mało miejsca bez zapełniania dysku. Zapisz czas, `run_id`, dostarczenie powiadomienia i potwierdzenie odbioru przez operatora. Dla próby odtworzenia dołącz dowód z porównania migracji i danych oraz pomiar względem uzgodnionego RTO.

## Dowód lokalny

Na macOS ARM64 17 grudnia 2026 wykonano dziewięć testów skryptu i powtórzono próbę odtworzenia stagingu na świeżym PostgreSQL 17. Po odtworzeniu wszystkie trzy kontrole zakończyły się kodem 0. Podniesienie progu wolnego miejsca, przeterminowanie znacznika i zatrzymanie bazy osobno dały kod 1 i zdarzenie właściwej kontroli. Po starcie bazy monitor ponownie zwrócił 0. W próbie znacznik odnosił się do zweryfikowanej kopii lokalnej. Dostarczenie powiadomień do docelowego kanału i potwierdzanie uploadu poza VPS pozostają w odbiorze operatora.
