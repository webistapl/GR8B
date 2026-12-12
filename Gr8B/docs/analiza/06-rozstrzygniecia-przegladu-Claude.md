# Rozstrzygnięcia przeglądu Claude Code

Rozstrzygnięcia architekta zatwierdzone zakresem zlecenia właściciela. Dokument uzupełnia analizę 03–05, nie zastępuje otwartych decyzji biznesowych P06–P09. Aktualny stan wykonania i zależności: GitHub Issues/Projects. Pierwsze zlecenie: [instrukcja Claude Code](../backlog/CLAUDE-FIRST-TASK.md).

## Blokery i pytania implementacyjne

| ID | Rozstrzygnięcie i odbiór |
|---|---|
| B-01 | Właściciel zlecił scalenie PR #114. Po faktycznym merge gałąź TSK-001 powstaje z aktualnego origin/master w czystym worktree. Sam ten dokument nie potwierdza merge. |
| B-02, Q-01, Q-02 | TSK-001 usuwa stałe poświadczenia z wersjonowanej konfiguracji/kodu i opisuje konfigurację zewnętrzną. Zastane lokalne zmiany pozostają nietknięte. Operacyjne zmiany środowisk, poświadczenia przyszłego VPS i przepisywanie historii są poza zadaniem. Uzgodnienia dotyczące konkretnych dostępów pozostają poza publiczną dokumentacją. Nie blokują przygotowania poprawki w izolacji. |
| B-03, Q-03 | Cel: .NET 10 LTS. US-003/TSK-005 obejmuje SDK, global.json, kompatybilne EF/Npgsql i narzędzia. Instrukcje Windows/macOS ARM64/Linux; test na danym systemie wolno deklarować tylko po wykonaniu. Modernizacja jest pilna, ale nie jest częścią TSK-001. |
| Q-04 | Rola przejściowa Admin, polityka UserAdministration, globalne wymaganie uwierzytelnienia. Usuń rozbieżne odwołania Administrator/SuperAdmin w zabezpieczeniach i menu, bez automatycznych zmian używanej bazy. |
| Q-05 | Zachowaj istniejące Sprzedaż,Admin. Pozostałe moduły mają przejściowo wymaganie logowania; pełny model praw realizuje US-035. Logi wymagają osobnej polityki SystemAdministration, obecnie Admin. Admin nie omija stanów, ilości ani izolacji spółek. |
| Q-06 | Publiczne: faktyczne akcje Account/Login GET/POST, Account/AccessDenied i obsługa błędów Error/Home.Error. Nie dodajemy health checka w TSK-001. Home/Index, GetEarningsData, Message i endpointy biznesowe wymagają logowania. Login POST nadal wymaga CSRF. Statyczne zasoby UI mogą być publiczne; pliki biznesowe nie trafiają pod publiczny wwwroot. |
| Q-07 | Wdroż transport CSRF w formularzach i AJAX: nagłówek RequestVerificationToken, token frameworka, wyłącznie żądania tego samego origin. DataTables pozostaje POST. Uwzględnij kolejność ładowania axios/jQuery. Dopuszczone zmiany widoków tylko w tym celu, bez IgnoreAntiforgeryToken i naprawiania niezwiązanych błędów sprzedaży. |
| Q-08 | Osobna komenda --bootstrap-admin, obsłużona przed parserem konfiguracji. Normalny start HTTP nie seeduje kont/ról. Konfiguracja Bootstrap:Enabled domyślnie false oraz AdminUserName/AdminEmail/AdminPassword spoza Git; hasło nie jest argumentem CLI. Komenda wymaga jawnego włączenia, nie uruchamia HTTP, błędy mają niezerowy exit code. Utworzenie konta i przypisania atomowe, wyniki Identity sprawdzane. Istniejący administrator daje no-op bez resetu; kolizja nazwy nie promuje innego konta. |
| Q-09 | Ochrona własnego konta i ostatniego aktywnego administratora w TSK-001: wspólny mechanizm transakcji Serializable obejmuje sprawdzenie i zapis wszystkich operacji odbierających dostęp. Konflikt wycofuje operację; ograniczone ponowienie ponownie sprawdza warunki. AssignRole dodaje istniejącą rolę idempotentnie, zachowując pozostałe. Testy sekwencyjne teraz, współbieżność PostgreSQL w TSK-063 po US-004. Nie tworzymy dodatkowego SQL Server/LocalDB wyłącznie dla testu. US-001 pozostaje otwarta do odbioru TSK-063; PR bezpieczeństwa można scalić wcześniej z jawnym brakiem dowodu współbieżności SQL Server. |
| Q-10 | Usuń martwy zagnieżdżony kontroler i jego widok po sprawdzeniu referencji, także loggera. Nie twórz drugiego kontrolera administracji. |
| Q-11 | Zachowaj czynny POST Account/Logout z CSRF. Nieużywane partiale poza TSK-001. |
| Q-12 | xUnit. Izolowane SQLite in-memory dla HTTP/Identity dopuszczalne; brak połączenia z bazą użytkownika i automatycznego bootstrapu. Minimalne szwy/projekt testowy mogą powstać w TSK-001, pełna macierz w TSK-002. PostgreSQL wymagany dla dowodu TSK-063. |
| Q-13 | W TSK-001: wspólny komunikat błędu logowania, pola password, uporządkowanie konkurencyjnego schematu Cookies po sprawdzeniu Identity. Podwójne mapowanie routingu poprawiaj tylko w zakresie koniecznym dla właściwych tras. Nie deklaruj całkowitego usunięcia enumeracji kont na podstawie samego komunikatu. |

## Trzy dodatkowe uwagi Developera

1. Współbieżność: odroczony test PostgreSQL ma własne [TSK-063 #115](https://github.com/webistapl/GR8B/issues/115). Sam poziom izolacji nie stanowi dowodu testowego.
2. `_PublicLayout.cshtml` należy do TSK-001. Publiczne strony nie odczytują danych biznesowych przez menu/liczniki/layout/middleware; sama obsługa uwierzytelnienia korzysta z Identity.
3. `SystemAdministration` jest oddzielne od `UserAdministration`; obie polityki mają na tym etapie rolę Admin.

## Zależności i kompletność analizy

| ID | Rozstrzygnięcie |
|---|---|
| U-01 | US-011 to silnik z wersjonowanym profilem, niezależny od Optimy. TSK-021 przechodzi do nowej US-032 zatwierdzającej P06 z wynikiem US-019. Profil PLN/2 miejsca/half-up jest wyłącznie fixture testowym, nie zatwierdzoną regułą biznesową. Można implementować silnik i roboczą edycję oferty; wydanie wersji, potwierdzenie zamówienia, zatwierdzenie rozliczenia i eksport wymagają zatwierdzonego profilu i kontroli na serwerze. Dlatego pełny odbiór R1 nadal wymaga P06. |
| U-02 | US-033/TSK-064: minimalny Linux CI restore/build/testy bez biznesowej bazy, niezależny od US-004. Brak testów jest jawny, nie raportowany jako ich sukces. Wymagany status w ochronie master dopiero po rzeczywistym udanym uruchomieniu stabilnego joba. US-029 pozostaje rozszerzeniem o PostgreSQL i bramki integracyjne. |
| U-03 | US-034 wydziela staging i TSK-059 z zależności od importu Optimy. US-030 dotyczy produkcyjnej bramki. Backup/restore US-031 może być przygotowany na staging; US-030 wymaga jego odbioru przed przyjęciem rzeczywistych danych. Nie tworzymy cyklu wdrożenie–backup. Pierwszy staging używa danych testowych; konfiguracja dostępów jest osobnym etapem. |
| U-04 | US-035 ma własny model praw i ekran administracji, testy nadania/odebrania oraz izolacji spółek. TSK-009 obejmuje spółki/członkostwo i kontekst, nie cały model praw. Chronione przejścia stanów zależą od US-035. Przydział praw konkretnym rolom biznesowym wymaga uzgodnienia, nie powstaje z przykładów w specyfikacji. |
| U-05 | Eslabon jest drugim projektem w repozytorium, poza Gr8B.sln i zakresem wdrażania Gr8B. Nie usuwamy go ani nie migrujemy bez osobnej decyzji. TSK-007 dokumentuje granice i własność modeli; przegląd konfiguracji/dependencies uwzględnia całe repozytorium. Nie tworzymy pierwszej spółki ESL na podstawie literału starego kodu. Znaczenie historycznej nazwy pozostaje pytaniem właściciela, bez blokowania TSK-001. |
| U-06 | US-036/TSK-067: osobne P2 dla inwentaryzacji i bezpiecznego wycofania nieużywanych zasobów wwwroot/_old oraz rozbieżności Bootstrap. Bez masowej modernizacji UI w TSK-001; usuwanie dopiero po sprawdzeniu referencji i layoutów. |
| U-07 | Wersjonowane ścieżki worktrees są względne wobec Git root. Snapshot utworzenia nie stanowi aktualnego statusu. Windowsowe worktrees nie są kopiowane na Maca; powstają ponownie z klonu. |
| U-08 | Dotychczasowa sesja była przeglądem. Implementację rozpoczynamy w czystym worktree z aktualnego origin/master po merge dokumentacji. Niezacommitowane uwagi i zmiany użytkownika nie są częścią PR. |

Liczba 6 ostrzeżeń pochodziła z builda przyrostowego, 119 zgłosił Claude dla pełniejszego builda. Nie są porównywalnym pomiarem. TSK-005/006 zapisują SHA, komendę i log nowej bazy porównawczej. Do macierzy TSK-002 należą także Home, Message, SalesOrderLine i jawne wyjątki Error. Stałe liczniki wiadomości pozostają demo-danymi P2, nie częścią poprawki autoryzacji.

## Granice gotowości

TSK-001 nie wymaga rozstrzygnięcia formatu Optimy, P06–P09, historii Eslabon ani przydziałów docelowych praw biznesowych. Wymaga zakresu powyżej, aktualnego zgłoszenia i czystej gałęzi od właściwej bazy. Codex odpowiada za specyfikację/backlog/review; Claude za implementację i dowody. Scalenie dokumentacji nie zamyka żadnego taska implementacyjnego i nie uruchamia aplikacji ani migracji.
