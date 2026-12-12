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

Zachowano: `css/sb-admin-2(.min).css`, `js/sb-admin-2(.min).js`, `js/csrf.js`, `LICENSE` i `README.md` szablonu (licencja MIT wymaga zachowania noty), `lib/bootstrap`, `lib/chart.js`, `lib/jquery`, `lib/jquery-validate`, `lib/jquery-validation-unobtrusive`.

## Ustalenia poza zakresem (nie naprawiane tutaj)

Test `StaticAssetReferenceTests` porównuje odwołania `~/...` z plikami (z rozróżnianiem wielkości liter, jak w CI na Linuksie). Wykrył cztery odwołania, które nie wskazują istniejących plików. Są jawną listą bazową testu; naprawa każdego z nich zmieni wynik testu, więc lista będzie musiała zostać zaktualizowana.

| Odwołanie | Widok | Problem |
|---|---|---|
| `lib/jquery-validation/dist/jquery.validate.min.js` oraz `lib/jquery-validation-unobtrusive/dist/...` | `_ValidationScriptsPartial.cshtml` (używana w ok. 25 widokach) | pliki są w `lib/jquery-validate/` i w `lib/jquery-validation-unobtrusive/` bez podkatalogu `dist` – walidacja po stronie klienta się nie ładuje |
| `lib/Chart.js/chart.umd.js` | `Home/Index.cshtml` | katalog nazywa się `lib/chart.js`; działa tylko na systemie plików bez rozróżniania wielkości liter |
| `lib/bootstrap/dist/js/bootstrap.bundle.min.js` | `Home/Index.cshtml` | plik leży w `lib/bootstrap/js/`; strona ładuje także Bootstrap z CDN |

## Dla architekta

- Układ `_Layout.cshtml` ładuje jednocześnie Bootstrap 4.6.2 (CSS) i Bootstrap 5.3.2 (CSS i JS) oraz 4.6.2 (JS) z CDN, a widok `Home` dodatkowo 5.3.3. Ujednolicenie wymaga decyzji i sprawdzenia ekranów – to osobne zadanie UI, nie część TSK-067.
- Zależność NuGet `popper.js 1.16.1` w `Gr8B.csproj` nie ma w kodzie odwołań; sugeruję usunąć ją przy porządkach zależności.
- Biblioteki z CDN nie mają SRI i nie są przypięte lokalnie (do rozważenia przy zadaniach bezpieczeństwa).
- Nie sprawdzano ekranów w przeglądarce: aplikacja nie była uruchamiana (wymaga bazy). Dowodem jest brak odwołań oraz zielone testy (116).