# Pierwsza praca Claude Code — US-001 / TSK-001

## Cel

Zabezpiecz istniejącą aplikację MVC przed nieuprawnioną administracją i usuń stałe hasło administratora. To mały PR bezpieczeństwa, przed zmianą bazy i rozbudową procesów.

## Zakres

1. Przeczytaj US-001 w [backlogu](README.md) oraz SEC-01–SEC-05/SEC-07 w [audycie](../analiza/03-audyt-kodu.md).
2. Sprawdź bieżący stan Git i zastane zmiany. Nie nadpisuj zmian użytkownika w AppDbContext.cs ani appsettings.json.
3. Dodaj domyślne wymaganie logowania i jawne wyjątki dla niezbędnych ekranów publicznych. Administracja wymaga właściwego prawa; sam link menu nie zabezpiecza operacji.
4. Zabezpiecz zapisy administracyjne i pozostałe objęte akcje MVC przed CSRF. Wdroż transport tokenu w formularzach i AJAX (axios, DataTables POST, inline edit), wyłącznie do tego samego origin. Nie naprawiaj w tym celu niezwiązanych reguł sprzedaży.
5. Usuń stałe poświadczenia z wersjonowanej konfiguracji i kodu. Bootstrap wykonuje osobna jawna komenda `--bootstrap-admin`, obsłużona przed parserem konfiguracji, z dodatkowym `Bootstrap:Enabled` domyślnie false. Konfiguracja `Bootstrap:AdminUserName`, `Bootstrap:AdminEmail`, `Bootstrap:AdminPassword` pochodzi spoza Git; hasło nie jest argumentem CLI. Komenda nie uruchamia serwera HTTP; normalny start nie seeduje kont ani ról. Sprawdzaj wyniki Identity, zapewnij atomowość i idempotencję bez resetowania istniejącego administratora; kolizja nazwy nie promuje innego konta. Błąd daje niezerowy kod zakończenia. Nie wykonuj rotacji kont na działającej bazie.
6. Ujednolić role używane w zabezpieczanych akcjach. Usuń niejednoznaczność zagnieżdżonego kontrolera jako rzekomej ochrony UserController.
7. Przygotuj sposób weryfikacji izolowany od bazy użytkownika; TSK-002 realizuje testy macierzy dostępu i walidację pełnej story.

## Doprecyzowanie implementacyjne

- Kanoniczna rola przejściowa: `Admin`. Polityka `UserAdministration` chroni konta/role, a `SystemAdministration` diagnostykę logów; obecnie obie wymagają `Admin`. Globalnie wymagaj uwierzytelnienia. Zachowaj istniejące role biznesowe, bez automatycznych zmian na używanej bazie.
- Dodaj `_PublicLayout.cshtml` dla logowania, odmowy dostępu i publicznych stron błędów. Bez menu/liczników i odczytów biznesowych, także przez middleware. Obsługa logowania korzysta z Identity; login POST nadal wymaga CSRF.
- Zabezpiecz własne konto przed usunięciem/blokadą i ostatniego aktywnego administratora przed utratą dostępu. Sprawdzenie warunków oraz zapis obejmij jedną transakcją `Serializable`; wszystkie operacje odbierające dostęp administracyjny stosują ten sam mechanizm. Konflikt wycofuje operację; ewentualne ponowienie ponownie sprawdza warunki. Sam poziom izolacji nie stanowi dowodu poprawności.
- `AssignRole` dodaje istniejącą rolę idempotentnie, zachowując pozostałe. Sprawdzaj wyniki Identity. Usunięcie martwego zagnieżdżonego kontrolera wymaga sprawdzenia referencji. Zachowaj POST logout z CSRF; stosuj pola hasła typu password i wspólny komunikat nieudanego logowania.
- Testy sekwencyjne i HTTP wykonujemy w TSK-001/TSK-002, xUnit; SQLite in-memory może obsłużyć izolowane Identity. Test równoczesnej utraty ostatniego administratora jest odrębnym TSK-063 po US-004 na rzeczywistym PostgreSQL. Nie twórz tymczasowego SQL Server/LocalDB wyłącznie dla tego testu. W PR opisz brak weryfikacji współbieżności SQL Server. PR bezpieczeństwa można scalić wcześniej; US-001 pozostaje otwarta do odbioru TSK-063.
- Konfiguracja przyszłego VPS i operacyjne zmiany poświadczeń pozostają poza tym zadaniem.

## Odpowiedzialność za dokumentację i backlog

Codex jako architekt aktualizuje specyfikacje, instrukcje, kryteria odbioru i zależności w GitHub. Nie jest to zadanie Claude Code ani warunek, który Developer ma samodzielnie organizować. Claude realizuje wskazany zakres, zgłasza rozbieżności i dostarcza dowody w PR. Decyzję o scaleniu PR dokumentacyjnego podejmuje właściciel repozytorium; nie jest częścią implementacji TSK-001. Obowiązuje uzgodniony start gałęzi zadaniowej z aktualnego `origin/master` po scaleniu wymaganej dokumentacji.

## Poza zakresem

Nie zmieniaj providera bazy, modeli biznesowych, numeracji ani bibliotek UI w tym PR. Nie wdrażaj produkcji, nie uruchamiaj migracji i nie inicjalizuj kont na bazie użytkownika.

## Odbiór

Task: autoryzacja/CSRF są egzekwowane na serwerze, nie ma stałych poświadczeń, dotychczasowe logowanie i wylogowanie mają zachowaną ścieżkę. Story US-001 pozostaje otwarta do ukończenia TSK-002 i TSK-063 oraz sprawdzenia wszystkich kryteriów.

Rozstrzygnięcia wszystkich uwag B/Q/U i granice przyszłych decyzji: [rejestr przeglądu](../analiza/06-rozstrzygniecia-przegladu-Claude.md). P06–P09 oraz przeznaczenie historycznego Eslabon nie blokują TSK-001.

PR zawiera: identyfikatory US/TSK, opis chronionych operacji i wyjątków publicznych, wynik builda, wykonane sprawdzenia i ograniczenia. Codex ocenia diff, dowody testów i regresje; uwagi blokujące wymagają sprawdzonej poprawki. Nie wprowadzaj refaktoryzacji niezwiązanych z celem.
