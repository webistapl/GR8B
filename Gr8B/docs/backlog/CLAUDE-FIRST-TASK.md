# Pierwsza praca Claude Code — US-001 / TSK-001

## Cel

Zabezpiecz istniejącą aplikację MVC przed nieuprawnioną administracją i usuń stałe hasło administratora. To mały PR bezpieczeństwa, przed zmianą bazy i rozbudową procesów.

## Zakres

1. Przeczytaj US-001 w [backlogu](README.md) oraz SEC-01–SEC-05/SEC-07 w [audycie](../analiza/03-audyt-kodu.md).
2. Sprawdź bieżący stan Git i zastane zmiany. Nie nadpisuj zmian użytkownika w AppDbContext.cs ani appsettings.json.
3. Dodaj domyślne wymaganie logowania i jawne wyjątki dla niezbędnych ekranów publicznych. Administracja wymaga właściwego prawa; sam link menu nie zabezpiecza operacji.
4. Zabezpiecz zapisy administracyjne i pozostałe objęte akcje MVC przed CSRF, zachowując przesyłanie tokenów AJAX.
5. Usuń hasło wpisane w Program.cs. Bootstrap musi być jawnie włączany konfiguracją, pobierać sekret poza Git i sprawdzać wyniki. Nie wykonuj rotacji kont na działającej bazie.
6. Ujednolić role używane w zabezpieczanych akcjach. Usuń niejednoznaczność zagnieżdżonego kontrolera jako rzekomej ochrony UserController.
7. Przygotuj sposób weryfikacji izolowany od bazy użytkownika; TSK-002 realizuje testy macierzy dostępu i walidację pełnej story.

## Poza zakresem

Nie zmieniaj providera bazy, modeli biznesowych, numeracji ani bibliotek UI w tym PR. Nie wdrażaj produkcji, nie uruchamiaj migracji i nie inicjalizuj kont na bazie użytkownika.

## Odbiór

Task: autoryzacja/CSRF są egzekwowane na serwerze, nie ma stałych poświadczeń, dotychczasowe logowanie i wylogowanie mają zachowaną ścieżkę. Story US-001 pozostaje otwarta do ukończenia TSK-002 i sprawdzenia wszystkich kryteriów.

PR zawiera: identyfikatory US/TSK, opis chronionych operacji i wyjątków publicznych, wynik builda, wykonane sprawdzenia i ograniczenia. Codex ocenia diff, dowody testów i regresje; uwagi blokujące wymagają sprawdzonej poprawki. Nie wprowadzaj refaktoryzacji niezwiązanych z celem.
