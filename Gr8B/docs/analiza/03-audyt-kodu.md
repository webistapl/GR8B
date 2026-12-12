# Gr8B — audyt statyczny kodu i weryfikacja builda

Data: 12 grudnia 2026. Zakres: kod aplikacji MVC i kluczowych procesów ERP. To nie jest test penetracyjny, audyt zgodności ani audyt działającej infrastruktury.

## 1. Podstawa i ograniczenia

Przejrzano kontrolery, logikę aplikacyjną, konfigurację uruchomienia, model EF i relacje głównych dokumentów, migracje, ViewModels/DTO, mapowania, widoki i skrypty krytycznych operacji. Uzupełnieniem jest [mapa procesów](02-mapa-procesow-stan-obecny.md), która rozdziela modele, CRUD i brakujące przejścia.

Stan repozytorium: HEAD `1257cc5a4d6ca592f8c26e9536ad204f7fcbae07`; zastane zmiany `Models/AppDbContext.cs` i `appsettings.json` pozostawiono bez modyfikacji. Raport nie odtwarza treści haseł ani connection stringów.

Nie uruchamiano aplikacji ani endpointów na istniejącej bazie: start Program.cs inicjalizuje konta i role, więc nie jest operacją wyłącznie odczytową. Nie wykonywano migracji, resetów haseł, eksportów ani testów ataku. Bez dostępu do odizolowanego środowiska nie potwierdzono efektywnego schematu, działania filtrów zewnętrznych, konfiguracji reverse proxy ani skutków FK w aktualnej bazie.

P0 oznacza problem przed udostępnieniem aplikacji; P1 — przed odbiorem procesu lub fundamentu; P2 — jakość i utrzymanie. Ocena pewności: „kod” — bezpośrednio widoczne w źródłach; „do odtworzenia” — skutek zależy od danych, konfiguracji lub routingu.

## 2. Bezpieczeństwo i tożsamość

| ID / priorytet | Dowód | Ustalenie i skutek | Warunek weryfikacji poprawki |
|---|---|---|---|
| SEC-01 / P0 | `Controllers/UserController.cs:69,103,163,180,200,216`; `Program.cs:30` | Główny UserController nie ma Authorize; brak globalnej polityki wymagającej autoryzacji. Tworzenie kont, nadawanie ról, reset hasła i usuwanie użytkownika są dostępne bez widocznej kontroli dostępu. Zagnieżdżony kontroler chroniony rolą nie chroni kontrolera zewnętrznego. Pewność: kod. | Testy anonimowy/użytkownik/admin dla każdej akcji; admin może wykonać dozwoloną operację, pozostali nie mogą. |
| SEC-02 / P0 | `Controllers/UserController.cs`, akcje POST | Brak ValidateAntiForgeryToken i globalnej walidacji CSRF. Obecność tokenu w wygenerowanym formularzu nie oznacza jego walidacji na serwerze. Pewność: kod. | Żądania ze złą/brakującą parą cookie/token odrzucane dla zapisów sesji cookie. |
| SEC-03 / P0 | `Program.cs`, blok inicjalizacji administratora | Stałe poświadczenia administratora, bootstrap przy starcie; brak bezpiecznego procesu pierwszego uruchomienia. Pewność: kod. | Brak stałego hasła w kodzie i artefaktach; kontrolowany bootstrap i jawne sprawdzenie wyniku; rotacja, jeśli konto istniało. |
| SEC-04 / P0 | `Controllers/CustTablesController.cs`, `CrmContactPersonsController.cs`, `CrmActivityTablesController.cs`, `SalesQuotationTablesController.cs`, `SalesInvoiceTablesController.cs`, `ProjTablesController.cs`, `PurchOrdersController.cs`, `VendTablesController.cs`, `LogsController.cs` | Brak Authorize na tych kontrolerach i brak globalnej polityki w Program.cs. Menu filtrowane po rolach nie zabezpiecza bezpośredniego URL. Pewność: kod. | Domyślnie wymagane logowanie; testy uprawnień odczytu i zapisu; publiczne wyjątki jawne. |
| SEC-05 / P1 | `SalesQuotationTablesController.AddLineAjax`; `SalesOrdersController.EditLine/SaveLine/UpdateLineInline` | Brak widocznej kontroli CSRF dla zapisów pozycji; brak kontroli edytowalności dokumentu na serwerze. Pewność: kod. | Próby modyfikacji w niedozwolonym stanie i bez tokenu odrzucane. |
| SEC-06 / P1 | `SalesInvoiceTablesController.Create/Edit`; kontrolery CRUD z polami audytu | Formularz może ustawiać kwoty, autorów i flagi procesu, w tym IsPosted/IsExported. Bind dopuszcza pola, których użytkownik nie powinien ustalać bez operacji biznesowej. Pewność: kod. | Wysyłane dodatkowe pola nie zmieniają autorstwa, sum i stanu procesu. |
| SEC-07 / P1 | `UserController.AssignRole`; role Admin/Administrator/SuperAdmin w różnych miejscach | Różne nazwy ról; AssignRole usuwa wszystkie dotychczasowe role przed próbą nadania jednej, bez atomowości i ochrony ostatniego administratora. Pewność: kod. | Uzgodniony słownik ról; błąd nie zostawia konta bez uprawnień; ochrona administracji. |

Najpilniejszy problem to administracja użytkownikami. Nie wykonano próby wykorzystania luki na istniejących kontach. Ocena dotyczy polityk w repozytorium; ewentualna ochrona sieciowa poza aplikacją nie usuwa potrzeby autoryzacji operacji.

## 3. Procesy i integralność danych

| ID / priorytet | Dowód | Ustalenie i skutek | Warunek weryfikacji poprawki |
|---|---|---|---|
| FUN-01 / P1 | `Engine/NumberSequenceService.cs:61`; `Engine/SalesInvoiceService.cs:67` | Fakturowanie korzysta z przeciążenia rzucającego NotImplementedException. Pewność: kod. | Utworzenie dokumentu z poprawnego zamówienia zapisuje numer i dokument w uzgodnionym zakresie transakcji. |
| FUN-02 / P1 | `SalesQuotationTablesController.cs:79`; `Models/SalesQuotationLine.cs` | Dodanie pozycji nie ustawia ItemId i UnitId, choć są wymaganymi FK; DTO nawet nie ma tych identyfikatorów. Pewność: kod; odrzucenie zapisu zależy od istnienia rekordów 0 i faktycznych FK. | Poprawny towar/jednostka zapisują się; nieistniejące są odrzucane; walidacja przed zapisem. |
| FUN-03 / P1 | `SalesQuotationTablesController.cs:197-207`; `UserController.cs:237` | Kontrolery AJAX oferty i dodatkowy UsersController są klasami zagnieżdżonymi, nie publicznymi typami najwyższego poziomu odkrywanymi standardowo przez MVC. Brak własnego discovery. Pewność: kod; endpointy do odtworzenia w izolacji. | Test rzeczywistej tabeli endpointów i wywołania z UI; jednoznaczne trasy i model wiązania JSON. |
| FUN-04 / P1 | `Views/SalesOrders/Details.cshtml:187`; `SalesOrdersController.cs:410` | Przycisk zapisuje do UpdateLineInline, które zwraca przeliczoną kwotę bez zapisu. UI może sygnalizować sukces dla danych nietrwałych. Pewność: kod. | Zmiana istnieje po ponownym odczycie; handler obejmuje także nowo dodane pozycje. |
| FUN-05 / P1 | `SalesOrdersController.cs:421-483`; `SalesOrderLineEditDto.cs` | SaveLine myli RecId pozycji i nagłówka; nie ma osobnego SalesOrderId/ItemId; filtr sumy i numeracji używa RecId zamiast SalesOrderId. Pewność: kod. | Dwie pozycje w dwóch zamówieniach; dodanie/edycja zmienia tylko właściwy dokument i jego poprawną sumę. |
| FUN-06 / P1 | `Engine/SalesInvoiceService.cs:87-121`; inne kalkulacje pozycji | Netto faktury pomija rabaty; VAT bez uzgodnionej skali; brak wspólnego zaokrąglania; etykieta brutto na ofercie pokazuje kwotę bez VAT. Pewność: kod; skala podatku do uzgodnienia. | Przykłady liczbowe zaakceptowane biznesowo dla rabatu %, kwotowego, VAT, walut i zaokrągleń; zgodność nagłówka z pozycjami. |
| FUN-07 / P1 | `SalesOrdersController.cs:526`; `Engine/SalesInvoiceService.cs:164` | Anulowanie kontrolowane raz przez 7, raz przez enum 3. Słownikowe RecId nie są stabilnymi kodami. Pewność: kod. | Ten sam kod statusu daje te same uprawnione działania niezależnie od klucza słownika. |
| FUN-08 / P1 | `SalesOrdersController.cs:515`; `_EditSalesLine.cshtml` | Redirect faktury do SalesInvoices zamiast SalesInvoiceTables; partial edycji do SalesOrder zamiast SalesOrders, bez przesyłania RecId jako pola formularza. Pewność: kod. | Test nawigacji i rzeczywistego payloadu dla edycji i utworzenia dokumentu. |
| FUN-09 / P1 | Kontrolery dokumentów, metody Edit/Delete | Statusy i flagi edytowane w CRUD; brak automatu przejść, blokady zatwierdzonego dokumentu i ochrony przed usunięciem zależnie od stanu. Pewność: kod. | Macierz dozwolonych przejść i edycji weryfikowana w serwisie i testach. |
| FUN-10 / P1 | `Engine/SalesInvoiceService.cs:65-114`; `Models/SalesInvoiceLine.cs` | Stały termin i kurs, TaxGroupId=1, brak LineTypeId, nullable rzutowane bez walidacji, brak projektu nagłówka. Po naprawie numeratora mogą pojawić się następne błędy. Pewność: kod. | Walidacja wszystkich wymaganych relacji; projekt nagłówka i pozycji spójny; dane pochodzą z uzgodnionych parametrów. |
| FUN-11 / P1 | `ProjTablesController.cs:351-370` | Edycja projektu przesuwa CreatedDate do ModifiedDate; autor modyfikacji to literal tekstowy. Pewność: kod. | Data i autor utworzenia pozostają stałe po edycji, autor modyfikacji jest prawdziwy. |
| FUN-12 / P1 | `CrmActivityTablesController.cs:99,42` | Include na skalarnym OwnerId zamiast Owner; lista typu aktywności używa nieistniejącej właściwości TypeName zamiast Name. Pewność: kod; błąd listy może zależeć od pustego słownika. | Odczyt szczegółów i listy z niepustymi słownikami, widoczny właściciel. |
| FUN-13 / P2 | `Views/SalesQuotationTables/Details.cshtml`; `Views/SalesOrders/Details.cshtml` | Selekcja opisu/kodu towaru niespójna, identyfikator komórki sumy nieaktualizowany, błędna struktura tbody; stała waluta PLN. Pewność: kod. | Zapis i ponowna edycja nowej pozycji; poprawne kwoty i waluta po przeładowaniu. |
| FUN-14 / P2 | `ProjTablesController.Create` i `PrepareDropdownsAsync` | Create używa Code jako wartości statusu/prioritetu, po błędzie formularza listy używają RecId. Pewność: kod. | Ta sama wartość i etykieta przed/po błędzie walidacji, zgodna z FK. |
| FUN-15 / P2 | `InventTablesController.ToggleStatus` | Przy braku rekordu kod kontynuuje i dereferencjonuje null. Pewność: kod. | Nieistniejący id daje kontrolowaną odpowiedź, bez zapisu audytu. |
| FUN-16 / P1 | `Views/SalesQuotationTables/Details.cshtml:175` | Handler zapisu przesłania identyfikator karty przez `const quotationId = 1`. Dodanie pozycji trafia do niewłaściwej oferty, jeśli zapis przejdzie pozostałe błędy walidacji/FK. Pewność: kod. | Dodanie pozycji do dwóch różnych ofert zapisuje ją wyłącznie we właściwej; serwer sprawdza właściciela pozycji. |
| FUN-17 / P1 | `SalesQuotationTablesController.Create`, `ProjTablesController.Create`; modele i widoki Create | Non-nullable QuotationId/ProjId nie są dostarczane przez formularz, a ich nadanie następuje dopiero po ModelState. Przy domyślnej walidacji MVC mogą zatrzymać tworzenie dokumentu; model oferty zawiera też wymagane nawigacje. Pewność: kod; odtworzenie żądania w izolacji. | Test Create z rzeczywistego formularza bez numeru i nawigacji; model wejścia zawiera tylko dane użytkownika, numer jest nadawany serwerowo. |

## 4. Transakcje, numeracja i współbieżność

| ID / priorytet | Dowód | Ustalenie i skutek | Warunek weryfikacji poprawki |
|---|---|---|---|
| DAT-01 / P1 | `Engine/NumberSequenceService.cs:15-58` | Numerator ma Serializable, lecz zatwierdza własny zapis przed dokumentem. Brak retry dla konfliktu serializacji; wyjątek ponownie rzucany jako throw ex. Nie gwarantuje numerów bez luk ani wspólnej transakcji. | Równoległe żądania i awaria zapisu dokumentu mają uzgodniony wynik; retry obejmuje całą jednostkę pracy. |
| DAT-02 / P1 | `Engine/SalesInvoiceService.cs:37,58`; `Models/AppDbContext.cs`, sekcja SalesInvoiceTable | Odczyt „czy istnieje faktura” nie jest trwałą idempotencją; jawny unikalny indeks obejmuje InvoiceId, nie tożsamość żądania utworzenia dokumentu. TransactionScope wymaga weryfikacji izolacji i blokad u docelowego providera. Nie stwierdzono testem, że duplikat na pewno powstaje. | Równoległe ponowienie operacji daje jeden logiczny wynik lub kontrolowany konflikt; zachowanie częściowych faktur zdefiniowane osobno. |
| DAT-03 / P1 | `SalesQuotationTablesController.AddLineAjax`; mapowanie pozycji | LP=max+1 bez blokady lub ograniczenia unikalnego (nagłówek, LP); analogiczne błędy numeracji pozycji zamówienia. | Dwie równoległe operacje nie tworzą tej samej LP w dokumencie. |
| DAT-04 / P1 | Model EF i DTO dokumentów | Nie znaleziono tokenów współbieżności dla dokumentów biznesowych. Łapanie DbUpdateConcurrencyException bez tokenu nie wykrywa zwykłego nadpisania nowszej edycji. Nie dotyczy to odrębnych mechanizmów stamp w Identity. | Dwie edycje tej samej wersji kończą się konfliktem zamiast utraty zmian. |
| DAT-05 / P1 | `Models/PurchOrder*.cs`, `ProdOrder*.cs`; konfiguracje EF | Pola identyfikatorów bez pełnych relacji FK; float dla części ilości, różne typy identyfikatorów. | Nowy model ma jawne FK, jednolite typy ilości i RecId; baza odrzuca sieroty. |
| DAT-06 / P1 | Modele dokumentów i zapytania; `Services/DropdownProvider.cs` | Brak izolacji spółek. Cache klientów/projektów/zamówień ma globalne klucze i 60-minutowe życie. Dodanie samego filtra zapytań nie wystarczy do przyszłej ochrony cache i zapisów. | Dwie spółki nie widzą i nie zapisują cudzych dokumentów/relacji, także po rozgrzaniu cache i zmianie kontekstu. |

## 5. Audyt, model danych i migracje

| ID / priorytet | Dowód | Ustalenie i skutek | Warunek weryfikacji poprawki |
|---|---|---|---|
| MOD-01 / P1 | `Middleware/AuditMiddleware.cs`; `Engine/UserContextService.cs`; `SalesOrdersController.GetCurrentEmployeeIdAsync` | Claim Identity parsowany do long; inne ścieżki podstawiają 11, 0 lub 666. To nie jest wiarygodna identyfikacja autora. | Oddzielny identyfikator konta i pracownika, brak zastępczych wartości; test konta z nienumerycznym id. |
| MOD-02 / P1 | `Models/Extensions/AppDbContext.Extensions.cs:74`; implementacje IAuditableEntity | Automatyczny audyt obejmuje tylko CrmActivityTable; sam middleware nie rejestruje historii zmian wszystkich encji. | Jawnie określony zakres audytu obejmuje operacje krytyczne, także zadania w tle. |
| MOD-03 / P1 | `Program.cs:50-60`; `Data/AuthDBContext.cs`; migracje Designer | Dwa konteksty z modelami Identity; AuthDbContext ma też nawigację ApplicationUser.Employee, która może rozszerzyć model konwencjami. Brak jawnej własności tabel i znalezionych osobnych migracji AuthDbContext. | Inspekcja rzeczywistego modelu obu kontekstów i skryptów migracji; każda tabela ma jednego właściciela. |
| MOD-04 / P1 | `Migrations/20250624085933_SyncModelWithDatabase.cs`; `updateDB.ps1` | Migracja usuwa tabele Identity. Skrypt próbuje Remove-Migration -Force, a potem Add-Migration/Update-Database. Nie jest bezpiecznym procesem wdrożeniowym ani przenośnym dotnet CLI. | Nowa baza PostgreSQL odtwarzana z kontrolowanych migracji bez odwołania do destrukcyjnej historii MSSQL. |
| MOD-05 / P1 | `Models/AppDbContext.cs`; paczki SqlServer/SqlClient i sink MSSqlServer | Typy i funkcje SQL Server, widok ProdOrderView, sekwencja załączników. Brak Npgsql. Zmiana connection stringa nie migruje modelu. | Wygenerowany i wykonany skrypt PostgreSQL; testy relacyjne na pustej bazie. |
| MOD-06 / P1 | `Models/CrmOpportunityTable.cs`, `SalesOpportunity.cs`, `CustInvoice*.cs`, `SalesInvoice*.cs`, `NumberSequnce*.cs` | Równoległe modele tych samych pojęć; część nieużywana w operacjach. Nie należy przenosić ich wszystkich automatycznie do nowej bazy. | Kanoniczny model i mapa: zachować/scalić/wycofać, bez domyślnego zachowywania duplikatów. |
| MOD-07 / P2 | `Extensions/SalesOrder.cs` vs `Models/SalesOrder.cs` | Osobne klasy w różnych namespace, nie części tego samego typu; dodatkowy BaseEntity ma Recid obok RecId. | Usunięta niejednoznaczność odpowiedzialności; brak przypadkowego użycia starego modelu. |
| MOD-08 / P2 | Konfiguracja SalesOrder; rozszerzenia AppDbContext i atrybuty EntityAppField/NotMapped | Mieszanie ignorowania i ponownego jawnego mapowania nawigacji autorów. Nie wszystkie Include używane przez kontrolery zgadzają się z końcowym modelem. | Test zbudowania modelu i odczytów Include na uzgodnionym providerze, nie tylko kompilacja. |

## 6. Utrzymanie, raportowanie i przenośność

| ID / priorytet | Dowód | Ustalenie | Weryfikacja |
|---|---|---|---|
| OPS-01 / P1 | `Gr8B.csproj`, wynik build | NU1903 AutoMapper 14.0.0; NU1701 dla zależności starego Identity/EF6. Nie przeprowadzono świeżego audytu pakietów ani analizy wykorzystywalności advisory. | Aktualny audyt zależności, usunięte niepotrzebne EF6/Identity 2.x; poprawki zweryfikowane buildem i testami. |
| OPS-02 / P1 | Pliki repozytorium | Nie znaleziono projektu testowego, Dockerfile, Compose, pipeline ani testów izolacji spółek. | Powtarzalny build i testy integracyjne w środowisku docelowym. |
| OPS-03 / P2 | `HomeController.GetEarningsData` | Raport agreguje miesiące różnych lat, wszystkie waluty i statusy; ładuje zamówienia do pamięci; nazywa ich sumę earnings. | Definicja miary, roku, waluty i stanów; agregacja na serwerze. |
| OPS-04 / P2 | Index kontrolerów, menu i layout | Wiele pełnych ToList, wielokrotne zapytania menu, zapytanie do bazy nawet przy renderowaniu ekranu logowania. Bez pomiarów nie określono limitu użytkowników lub czasu odpowiedzi. | Paginacja i limity; pomiary na reprezentatywnych danych. |
| OPS-05 / P2 | `Views/Shared/_Layout.cshtml` | Równoczesne Bootstrap 4 i 5, różne atrybuty data-toggle/data-bs-toggle oraz zależności CDN. | Jeden uzgodniony zestaw UI i sprawdzenie modali, zakładek, walidacji i skryptów. |
| OPS-06 / P2 | `Controllers/LogsController.cs`; Views | Akcje zwracają widoki Logs, których nie znaleziono. SalesOrderLineController.Index także nie ma odpowiadającego widoku. | Inwentaryzacja endpointów i smoke test widoków; martwe akcje usunięte lub uzupełnione. |
| OPS-07 / P2 | `updateDB.ps1`, brak global.json | Zależność od komend konsoli migracji Visual Studio i brak przypięcia SDK utrudniają odtwarzanie na macOS/Linux. | Instrukcje dotnet CLI oraz jednoznaczne SDK i narzędzia; weryfikacja Windows i Apple Silicon w dalszym etapie. |

## 7. Wykonana weryfikacja

Wykonano:

```text
dotnet build Gr8B.csproj --no-restore --nologo -v quiet -p:OutputPath=bin/Analysis/
```

Wynik: powodzenie, 0 błędów, 6 ostrzeżeń zależności (3×NU1903, 3×NU1701), czas raportowany przez build 35,19 s. Wynik zapisano w ignorowanym `obj/analysis-build.log`; artefakty w ignorowanym `bin/Analysis/`. Użyto lokalnych zasobów NuGet, bez nowego restore. Liczba ostrzeżeń tego uruchomienia nie dowodzi usunięcia wcześniejszych ostrzeżeń kompilatora: kompilacja może wykorzystywać wyniki przyrostowe.

Osobny katalog wyniku rozwiązał wcześniejszą blokadę DLL zajętego przez uruchomiony proces. Nie zatrzymywano procesu użytkownika. Nie uruchamiano testów automatycznych — nie znaleziono projektu testowego. Po analizie zmieniono wyłącznie dokumentację; nie naprawiano aplikacji ani nie wykonywano migracji.

## 8. Wnioski do etapu projektowania

Można zachować platformę MVC, część struktur nagłówek/pozycje i istniejące ekrany jako materiał wejściowy. Przed rozwojem należy ustalić własność danych Identity, model spółki, kanoniczne modele dokumentów, kalkulację i statusy. Nowa pusta baza pozwala opracować kontrolowany model Code First bez kosztu transferu danych historycznych.

Ten raport identyfikuje problemy i warunki sprawdzenia poprawek. Nie jest jeszcze backlogiem ani poleceniem wdrożenia wszystkich sugestii. Priorytety należy przenieść do hierarchii prac po ustaleniu procesów docelowych w etapie 2. KSeF pozostaje wyłączony z zakresu projektu.

## 9. Uzupełnienie po przeglądzie Claude Code

[Rozstrzygnięcia B/Q/U](06-rozstrzygniecia-przegladu-Claude.md) uzupełniają zakres audytu i pierwszej poprawki. Liczba 119 ostrzeżeń zgłoszona przez Claude dotyczy pełniejszego builda i nie została tu niezależnie odtworzona; historyczne 6 ostrzeżeń z §7 pozostaje wynikiem konkretnego uruchomienia przyrostowego, nie bazą jakości całego kodu. TSK-005/006 zapisują nowy powtarzalny pomiar z SHA i komendą.

Macierz SEC-04 wymaga także HomeController, MessageController i SalesOrderLineController oraz jawnych wyjątków dla akcji błędów. Eslabon jest drugim projektem w repozytorium poza Gr8B.sln i zakresem wdrażania Gr8B; jego usunięcie/migracja nie są dorozumiane. Przegląd konfiguracji i zależności powinien uwzględniać całe repozytorium. TSK-007 dokumentuje granice modeli; literał ESL nie stanowi uzgodnienia pierwszej spółki. Zasoby wwwroot/_old i Bootstrap otrzymują osobne US-036/TSK-067, poza pierwszym PR autoryzacji.
