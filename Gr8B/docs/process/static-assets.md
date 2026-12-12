# Inwentaryzacja zasobów statycznych (TSK-067 / US-036)

Stan na 2026-12-12. Zakres: `Gr8B/wwwroot`. Ten PR usuwa wyłącznie zasoby, do których nie ma żadnego odwołania; nie zmienia ekranów ani układu stron.

## Zasady oceny

Zasób uznano za zbędny, gdy żaden widok `.cshtml`, kontroler, `Program.cs`, `Gr8B.csproj` ani zasób CSS/JS używany przez widoki nie wskazuje go (`~/...`, URL, `url()`, `import`). Sprawdzono też, że żaden widok nie linkuje do statycznych stron `*.html` (`_LogoutModalPartial.cshtml` wskazuje `login.html`, ale ta częściowa nie jest nigdzie dołączona).

## Usunięte (2952 → 297 plików śledzonych w wwwroot)

| Zasób | Powód |
|---|---|
| `_old/` (Bootstrap 5, jQuery, jQuery Validation – kopia szablonu MVC) | brak odwołań |
| `vendor/` (Font Awesome, Bootstrap 4, jQuery, DataTables, Chart.js – kopia SB Admin 2) | brak odwołań; układ ładuje te biblioteki z CDN |
| `scss/`, `gulpfile.js`, `package*.json`, `.browserslistrc`, `.travis.yml`, `PRO_UPGRADE.txt` | źródła i narzędzia budowy szablonu; nie używane przez aplikację |
| Strony demonstracyjne `*.html` (index, login, register, tables, charts itd.) | publicznie serwowane przez `UseStaticFiles`, bez odwołań z aplikacji |
| `js/demo/`, `img/`, `gr8b/gr8b.css` | brak odwołań |
| `lib/bootstrap-modal`, `lib/datatables`, `lib/datatables-plugins`, `lib/jquery-easing`, `lib/jquery-validation-engine`, `lib/popper.js` | brak odwołań (DataTables ładowane z CDN) |

Manifest LibMan (`Gr8B/libman.json`) zawiera teraz wyłącznie pięć zachowanych bibliotek; sześć wycofanych wpisów (jquery-easing, popper.js, datatables-plugins, jQuery-Validation-Engine, datatables, bootstrap-modal) usunięto, aby `libman restore` ich nie odtwarzał. Czyste odtworzenie (kopia manifestu w pustym katalogu, LibMan 3.0.71) przywraca dokładnie: bootstrap, Chart.js, jquery, jquery-validate, jquery-validation-unobtrusive. Test `LibmanManifestMatchesLibDirectories_AndExcludesRetiredLibraries` pilnuje zgodności manifestu z katalogami `wwwroot/lib` oraz braku wycofanych bibliotek.

Zachowano: `css/sb-admin-2(.min).css`, `js/sb-admin-2(.min).js`, `js/csrf.js`, `LICENSE` i `README.md` szablonu (licencja MIT wymaga zachowania noty), `lib/bootstrap`, `lib/chart.js`, `lib/jquery`, `lib/jquery-validate`, `lib/jquery-validation-unobtrusive`.

## Ustalenia poza zakresem (nie naprawiane tutaj)

Test `StaticAssetReferenceTests` porównuje odwołania `~/...` z plikami (z rozróżnianiem wielkości liter, jak w CI na Linuksie). Wykrył cztery odwołania, które nie wskazują istniejących plików. Są jawną listą bazową testu; naprawa każdego z nich zmieni wynik testu, więc lista będzie musiała zostać zaktualizowana.

| Odwołanie | Widok | Problem |
|---|---|---|
| `lib/jquery-validation/dist/jquery.validate.min.js` oraz `lib/jquery-validation-unobtrusive/dist/...` | `_ValidationScriptsPartial.cshtml` (używana w ok. 25 widokach) | pliki są w `lib/jquery-validate/` i w `lib/jquery-validation-unobtrusive/` bez podkatalogu `dist` – walidacja po stronie klienta się nie ładuje |
| `lib/Chart.js/chart.umd.js` | `Home/Index.cshtml` | zatwierdzony katalog nazywa się `lib/chart.js`, a manifest LibMan odtwarza `lib/Chart.js`; na Linuksie bez `libman restore` plik nie istnieje |
| `lib/bootstrap/dist/js/bootstrap.bundle.min.js` | `Home/Index.cshtml` | plik leży w `lib/bootstrap/js/`; strona ładuje także Bootstrap z CDN |

## Dla architekta

- Układ `_Layout.cshtml` ładuje jednocześnie Bootstrap 4.6.2 (CSS) i Bootstrap 5.3.2 (CSS i JS) oraz 4.6.2 (JS) z CDN, a widok `Home` dodatkowo 5.3.3. Ujednolicenie wymaga decyzji i sprawdzenia ekranów – to osobne zadanie UI, nie część TSK-067.
- Zależność NuGet `popper.js 1.16.1` w `Gr8B.csproj` nie ma w kodzie odwołań; sugeruję usunąć ją przy porządkach zależności.
- Biblioteki z CDN nie mają SRI i nie są przypięte lokalnie (do rozważenia przy zadaniach bezpieczeństwa).
## Smoke test w przeglądarce (R2 z review Codexa)

Host: `Gr8B.Tests/SmokeHost.cs` (test pomijany bez zmiennej `GR8B_SMOKE_DIR`) uruchamia aplikację na Kestrel z izolowanymi bazami SQLite in-memory (Identity) i jednorazowym kontem administratora; nie dotyka bazy użytkownika. Skrypt: `Gr8B.Tests/smoke/smoke.js` (playwright-core, Microsoft Edge headless). Bazy ERP nie da się utworzyć na SQLite (sekwencje), więc ekrany ERP i dane `Home` czekają na PostgreSQL (US-004); to blokada dowodu dla tych ekranów, nie ich zaliczenie.

Porównano ten sam skrypt na `d368c69` (master, przed) i na gałęzi PR (po), 2026-12-12; wyniki zasobów i konsoli były identyczne:

| Scenariusz | Wynik przed i po |
|---|---|
| Logowanie publiczne: błędne hasło | komunikat „Nieprawidłowy login lub hasło.”, pozostanie na `/Account/Login`; `csrf.js` i CSS 200 |
| Logowanie poprawne | przekierowanie na `/`; `/` zwraca 500 (brak tabel ERP w hoście izolowanym) |
| `/Admin/Roles/Create` z pustą nazwą | walidacja serwerowa „Role name is required”; skrypty jQuery Validation 404 (stan zastany) |
| `/User`: modal „Nowy użytkownik” + AJAX z tokenem CSRF | modal otwiera się, `POST /User/AjaxCreate` z nagłówkiem `RequestVerificationToken` → 200; ten sam POST bez tokenu → 400 |
| `/Home` | 500 z powodu braku tabel ERP; wykres Chart.js niezweryfikowany |

Zastane błędy, identyczne przed i po (nie są regresją tego PR): 404 dla dwóch skryptów jQuery Validation, `SyntaxError: Unexpected token '<'` (żądanie nieistniejącego skryptu kończy się odpowiedzią HTML) oraz po poprawnym AJAX toast sukcesu razem z toastem „Nieoczekiwany błąd serwera” (wyjątek po sukcesie w obsłudze zamknięcia modala; modal się nie zamyka). Żadnego nowego 404 ani błędu konsoli po usunięciu 2655 plików.

Uruchomienie: `GR8B_SMOKE_DIR=<katalog> dotnet test Gr8B.Tests --filter SmokeHost`, następnie `node Gr8B.Tests/smoke/smoke.js <katalog> <etykieta> <wynik.json>` i utworzenie pliku `stop` w katalogu.