# Gr8B — mapa procesów stanu obecnego

Data przeglądu: 12 grudnia 2026. Etap 1: rozpoznanie istniejącego kodu, bez projektowania docelowych procesów i bez publikacji backlogu.

## Zakres i sposób czytania

Analiza dotyczy aplikacji `Gr8B.csproj`, jedynego projektu wskazanego w nadrzędnym `Gr8B.sln`. Podstawa: lokalny HEAD `1257cc5a4d6ca592f8c26e9536ad204f7fcbae07` wraz z zastanymi zmianami w `Models/AppDbContext.cs` i `appsettings.json`. Ustalenia odnoszą się do tego drzewa roboczego, nie wyłącznie do commita.

Przejrzano wszystkie pliki kontrolerów aplikacji, serwisy Engine/Services, mapowania, modele i konfiguracje kluczowych dokumentów oraz powiązane widoki i skrypty operacji. Inwentaryzacja obejmuje też obszary obecne wyłącznie jako modele. Zależności i kod bibliotek w wwwroot nie zostały objęte pełnym audytem źródeł.

Inwentaryzacja plików: 19 plików C# w Controllers (w tym BaseController), 87 widoków Razor w Views i 116 jawnych deklaracji DbSet w AppDbContext. To liczby plików/deklaracji, nie liczba działających ekranów, endpointów lub rzeczywistych tabel.

Oznaczenia:

| Ocena | Znaczenie |
|---|---|
| Kod operacji | Istnieją akcja, zapis/odczyt i odpowiedni ekran; nie oznacza potwierdzenia działania na bazie |
| Częściowy | Istnieją elementy, ale wykryto brak lub niespójność ścieżki |
| Zablokowany | Kod zawiera konkretną przeszkodę wykonania danej ścieżki |
| Model | Jest struktura danych, nie znaleziono obsługującego procesu UI/serwisu |
| Brak implementacji | Nie znaleziono wymaganej operacji w kodzie aplikacji |

To mapa statyczna. Nie uruchamiano scenariuszy w przeglądarce ani zapisów na istniejącej bazie. Nie oznaczono żadnego przebiegu jako zweryfikowanego od początku do końca. Nazwy tabel poniżej pochodzą z konfiguracji EF, a nie z inspekcji rzeczywistej bazy.

## 1. Obraz całości

```mermaid
flowchart LR
    L[Lead: model] -. brak konwersji .-> C[Klient: CRUD]
    L -. relacja modelu .-> O[Szansa: dwa modele]
    C --> K[Kontakt: CRUD]
    C --> A[Aktywność CRM: częściowa]
    O -. brak operacji .-> Q[Oferta: częściowa]
    Q -. brak konwersji .-> S[Zamówienie: częściowe]
    S --> F[Tworzenie faktury: zablokowane]
    I[Faktura: osobny CRUD] -. brak eksportu .-> E[Księgowość]
    P[Projekt: CRUD i częściowy podgląd] --> S
    P -. relacja EF .-> Q
    P -. pole ProjId .-> B[Zakup: CRUD nagłówka]
    S -. identyfikatory w modelu .-> R[Produkcja: modele]
    R -. relacja EF .-> W[Praca: modele WorkCard]
```

Strzałka ciągła oznacza istniejącą operację albo użyte powiązanie w odczycie/zapisie, nie dowód sprawności. Przerywana jest opisana jako relacja strukturalna lub brak przejścia. Nie ma obecnie kompletnego procesu szansa → oferta → zamówienie → dokument roboczy → eksport.

## 2. CRM i kartoteka klienta

| ID | Ekran / operacja | Reguły odczytane z kodu | Tabele / zmiana stanu / wynik | Ocena |
|---|---|---|---|---|
| CRM-01 | `/CustTables`, Index | Opcjonalne wyszukiwanie po CustName; odczyt typu klienta | CustTable, CustomerTypeTable; lista bez stronicowania serwerowego | Kod operacji |
| CRM-02 | `/CustTables/Create`, GET/POST | Domyślny kraj i typ mają RecId=1, IsActive=true; ModelState, mapowanie VM, sprawdzenie typu klienta | Zapis CustTable; numer/alias podawany z formularza | Częściowy: brak numeracji, wartości domyślne zależne od danych |
| CRM-03 | `/CustTables/Details/{id}` | Odczyt klienta, zamówień i kontaktów | CustTable → SalesOrder, CrmContactPerson; karta klienta | Kod operacji; bez pełnego obrazu szans i ofert |
| CRM-04 | `/CustTables/Edit/{id}` | Zgodność id, ModelState, mapowanie na odłączoną encję i Update | Aktualizacja CustTable | Kod operacji; brak kontroli współbieżności |
| CRM-05 | `/CustTables/Delete/{id}`, POST | Jeśli są zamówienia lub kontakty: dezaktywacja, w przeciwnym razie fizyczne usunięcie | IsActive=false albo DELETE CustTable | Częściowy: nie uwzględnia wszystkich innych referencji |
| CRM-06 | `/CrmContactPersons`, Create/Edit/Details/Delete | Standardowy CRUD; klient, dział, stanowisko wybierane jako RecId | CrmContactPerson; IsActive i IsMainContact ustawiane w formularzu | Kod operacji; brak wykrytej reguły jednego głównego kontaktu |
| CRM-07 | `/CrmActivityTables`, Index | Filtry typu, pracownika i klienta, sortowanie, strony po 10; AJAX zwraca partial | CrmActivityTable, CrmActivityTypeTable, CustTable, CrmContactPerson | Częściowy: błędna nazwa TypeName w SelectList; Owner nie jest dołączany |
| CRM-08 | `/CrmActivityTables/Create/Edit/Delete` | ModelState, częściowo usuwane błędy nawigacji; fizyczny zapis/usunięcie | CrmActivityTable; audyt przez IAuditableEntity; bez stanu zakończenia aktywności | Częściowy: Edit nie odtwarza listy Owner; różna obsługa walidacji Create/Edit |
| CRM-09 | `/CrmActivityTables/Details/{id}` | Include klienta, kontaktu, typu oraz OwnerId | Próba odczytu aktywności | Zablokowany: OwnerId jest polem skalarnym, nie nawigacją Include |
| CRM-10 | Rejestracja i kwalifikacja leada | Model zawiera StatusId i ConvertedToCustId | CrmLeadTable, CrmLeadStatusTable | Model; brak kontrolera, widoków i serwisu konwersji |
| CRM-11 | Prowadzenie szansy | CrmOpportunityTable: lead/klient, kontakt, etap, status, odpowiedzialny, wartość; SalesOpportunity: inny model etapu i prawdopodobieństwa | CrmOpportunityTable i SalesOpportunities | Model; brak kontrolera, ekranu i operacji wygrana/przegrana |
| CRM-12 | Utworzenie oferty ze szansy | Nie znaleziono operacji ani jawnego powiązania oferty z szansą | Brak zapisu łączącego oba procesy | Brak implementacji |

Dowody: `Controllers/CustTablesController.cs`, `Controllers/CrmContactPersonsController.cs`, `Controllers/CrmActivityTablesController.cs:40,92,114,129,150`; `Models/CrmLeadTable.cs`, `Models/CrmOpportunityTable.cs`, `Models/SalesOpportunity.cs`; `Views/CustTables/Details.cshtml`, `Views/CrmActivityTables/_CrmActivityTable.cshtml`.

Aktywność CRM należy do klienta i opcjonalnie kontaktu; nie ma w niej odnośnika do szansy lub projektu. ProjActivity jest odrębnym modelem aktywności projektu — nie znaleziono synchronizacji tych dwóch pojęć. Samo zapisanie daty aktywności nie realizuje terminarza z przypomnieniami ani zadania z cyklem życia.

## 3. Ofertowanie

| ID | Ekran / operacja | Reguły odczytane z kodu | Tabele / zmiana stanu / wynik | Ocena |
|---|---|---|---|---|
| SAL-Q01 | `/SalesQuotationTables`, Index | Odczyt klienta, waluty, warunków, projektu, zamówienia, statusu i autorów | SalesQuotationTable i słowniki; lista | Kod operacji; pobierana cała lista |
| SAL-Q02 | `/SalesQuotationTables/Create`, GET | PLN wyszukiwany po kodzie, domyślne płatności i status po IsDefault; pierwszy aktywny DeliveryTerm; ważność 14 dni | Przygotowanie nagłówka | Częściowy: brak jawnej obsługi brakujących słowników |
| SAL-Q03 | Create, POST | Najpierw ModelState, potem autor i numer SQ dla stałej spółki ESL; kontrola powtórzenia numeru | SalesQuotationTable; status z formularza/domyślnej wartości, brak operacji wysłania | Częściowy: numer wymagany przez model, ale powstaje dopiero po ModelState |
| SAL-Q04 | `/SalesQuotationTables/Details/{id}` | Nagłówek i pozycje po QuotationId; IsEditable wyliczane dla kodu ROB | SalesQuotationTable, SalesQuotationLine; suma LineAmount | Częściowy: IsEditable nie steruje edycją w widoku ani w zapisie |
| SAL-Q05 | Przycisk dodania pozycji, POST `/AddLineAjax` | JSON VM; jedynie kontrola QuotationId>0; LP=max+1; kwota=Qty×Price×(1−rabat/100) | INSERT SalesQuotationLine | Zablokowany dla prawidłowych FK: kod nie ustawia wymaganego ItemId i UnitId |
| SAL-Q06 | Zapis istniejącej pozycji, zamierzony `/SalesQuotationTables/UpdateLineInline` | Metoda znajduje się w zagnieżdżonym SalesQuotationTablesAjaxController; przyjmuje parametry proste | Zamierzona aktualizacja SalesQuotationLine | Zablokowany przy standardowym odkrywaniu kontrolerów; dodatkowo UI wysyła JSON, metoda nie używa FromBody DTO |
| SAL-Q07 | `/SalesQuotationTables/Edit/{id}`, POST | Zgodność id; usuwa wybrane błędy ModelState; Update całej encji | Zmiana nagłówka, w tym statusu i odnośnika do zamówienia | Częściowy: bez przejść biznesowych i blokady zatwierdzonego dokumentu |
| SAL-Q08 | `/SalesQuotationTables/Delete/{id}`, POST | Odczyt i Remove nagłówka | Fizyczne usunięcie | Kod operacji; brak reguły zależnej od stanu lub dokumentów źródłowych |
| SAL-Q09 | Wysłanie / wersjonowanie / akceptacja / utrata / konwersja do zamówienia | Nie znaleziono odpowiadających operacji | Brak dziennika wersji i tworzenia SalesOrder z oferty | Brak implementacji |

Dowody: `Controllers/SalesQuotationTablesController.cs:50,78,111,149,197,207,252,318`; `ViewModels/SalesQuotationLineVM.cs`; `Models/SalesQuotationLine.cs`; `Views/SalesQuotationTables/Details.cshtml:175-210`; konfiguracja FK `Models/AppDbContext.cs`, sekcja SalesQuotationLine.

Dodatkowe niespójności UI: handler zapisu deklaruje lokalne `const quotationId = 1`, które przesłania poprawny identyfikator karty i wysyła nową pozycję do oferty o RecId=1. Kod towaru i opis mają tę samą klasę line-desc, zapis nie wysyła ItemId ani UnitId; po nadaniu identyfikatora nowemu wierszowi nie zmienia id komórki Total; pole „kwota brutto” pokazuje sumę LineAmount, choć kalkulacja nie zawiera VAT. Formatowanie waluty w JavaScript jest na sztywno PLN, niezależnie od waluty oferty. Metoda AddLineAjax ma trasę atrybutową bez prefiksu kontrolera: nie należy dokumentować jej jako `/SalesQuotationTables/AddLineAjax`.

## 4. Zamówienia sprzedaży

| ID | Ekran / operacja | Reguły odczytane z kodu | Tabele / zmiana stanu / wynik | Ocena |
|---|---|---|---|---|
| SAL-S01 | `/SalesOrders`, Index / POST LoadData | Rola Sprzedaż lub Admin; filtr handlowca w Index; pełna lista | SalesOrder, klient, pracownik, status, typ | Kod operacji; LoadData jest osobną projekcją |
| SAL-S02 | `/SalesOrders/Create`, GET/POST | ModelState; numer, status i TotalAmount przyjęte z VM; CreatedUser zwracany jako 0 dla zalogowanego konta | INSERT SalesOrder, bez pozycji i bez numeratora | Częściowy: widok nie udostępnia wszystkich wymaganych pól, np. SalesRepId |
| SAL-S03 | `/SalesOrders/Edit/{id}`, GET/POST | Zgodność id; odczyt śledzonej encji; przepisanie pól VM | UPDATE SalesOrder, także numeru, statusu i kwoty | Kod operacji; bez walidacji przejścia stanu i sumowania pozycji |
| SAL-S04 | `/SalesOrders/Details/{id}` | Mapowanie nagłówka i pozycji; obliczenie CanCreateInvoice | SalesOrder, SalesOrderLine; karta i przycisk faktury | Kod odczytu; obsługa pozycji jest niespójna |
| SAL-S05 | Zapis pozycji z karty → UpdateLineInline | Serwer liczy Qty×Price×(100−rabat)/100 | Wyłącznie JSON z kwotą; brak SaveChanges | Częściowy: operacja demonstracyjna, nie zapisuje danych |
| SAL-S06 | GET/POST EditLine | DTO waliduje Qty, cenę i rabat; istniejąca pozycja po RecId | UPDATE SalesOrderLine.TotalLineAmount; ModifiedBy=666 | Częściowy: brak aktualizacji sumy nagłówka, stanu i obsługi rabatu kwotowego; partial wskazuje `/SalesOrder/EditLine`, a kontroler to SalesOrders |
| SAL-S07 | POST SaveLine | Próba utworzenia albo zmiany pozycji; wyszukiwanie i sumowanie po RecId | SalesOrderLine / SalesOrder | Zablokowany dla nowej poprawnej pozycji: brak SalesOrderId/ItemId; RecId używane jako klucz nagłówka i pozycji |
| SAL-S08 | `/SalesOrders/Delete/{id}`, POST | Remove bez sprawdzania stanu | DELETE SalesOrder | Kod operacji; wynik przy zależnościach zależy od FK |
| SAL-S09 | Potwierdzenie, anulowanie, realizacja, zamknięcie | Status jest edytowalnym polem; nie znaleziono osobnych operacji | Brak automatu stanów, dziennika potwierdzenia i realizacji ilości | Brak procesu biznesowego |
| SAL-S10 | Utworzenie zakupu / produkcji / pracy z zamówienia | Są pola referencyjne w modelach, nie znaleziono kodu generowania | Brak operacji zapisu dokumentu wynikowego | Brak implementacji |

Dowody: `Controllers/SalesOrdersController.cs:145,225,279,379,410,421,430,491,526`; `Views/SalesOrders/Create.cshtml`, `Views/SalesOrders/Details.cshtml`, `Views/SalesOrders/_EditSalesLine.cshtml`; `DTO/SalesOrderLineEditDto.cs`.

Nowe wiersze z karty nie otrzymują procedury zapisu: handler kliknięcia jest podpięty do przycisków istniejących w momencie inicjalizacji. Obliczenie sumy w DOM nie oznacza aktualizacji TotalAmount w bazie. W SaveLine nawet ponowne sumowanie dotyczy złego warunku i odbywa się przed utrwaleniem nowej/zmienionej wartości. Nie ma jednej obowiązującej kalkulacji wspólnej dla oferty, zamówienia i faktury.

## 5. Dokumenty fakturowe i eksport

| ID | Ekran / operacja | Reguły odczytane z kodu | Tabele / zmiana stanu / wynik | Ocena |
|---|---|---|---|---|
| SAL-I01 | Karta zamówienia → CreateInvoice | POST z CSRF; rola Sprzedaż/Admin; zamówienie nie ma statusu 7; istnieje linia ze statusem innym niż 7; brak jakiejkolwiek faktury do zamówienia | Wywołanie SalesInvoiceService z userId=666 | Częściowy: brak częściowego fakturowania, rozbieżność statusów z serwisem |
| SAL-I02 | SalesInvoiceService.CreateInvoiceFromSalesOrderAsync | TransactionScope; odczyt bez tracking; klient wymagany; ponowna kontrola istniejącej faktury; pobranie numeru przez interfejs | Planowany SalesInvoiceTable + SalesInvoiceLine | Zablokowany: jednoparametrowy numerator rzuca NotImplementedException |
| SAL-I03 | Zamierzona kalkulacja dokumentu z zamówienia | Qty×Price; VAT mnożony przez TaxRate bez /100; kopia rabatów bez ich odjęcia; kurs 1; termin 30 dni | Planowany Draft, Unpaid, IsPosted=false; sumy pozycji | Częściowy i niepoprawny; jednostka TaxRate nieustalona |
| SAL-I04 | Przekazanie do karty po utworzeniu | Redirect do SalesInvoices/Details | Brak takiego kontrolera w aplikacji | Zablokowany odnośnik po ewentualnym naprawieniu zapisu |
| SAL-I05 | `/SalesInvoiceTables`, Index/Details | Filtr po nazwie klienta; odczyt nagłówka i słowników | SalesInvoiceTable; karta bez dołączenia i prezentacji pozycji | Kod operacji nagłówka |
| SAL-I06 | `/SalesInvoiceTables/Create/Edit` | Standardowy ModelState i Bind obejmujący kwoty, stany, autorów, IsPosted i IsExported | Bezpośredni zapis nagłówka | Częściowy: omija reguły serwisu tworzenia z zamówienia |
| SAL-I07 | `/SalesInvoiceTables/Delete`, POST | Remove bez kontroli statusu | Fizyczne usunięcie | Kod operacji, bez ochrony dokumentu utrwalonego |
| SAL-I08 | Zatwierdzenie do eksportu / utworzenie paczki / ponowienie / potwierdzenie importu | Nie znaleziono serwisu ani endpointów | IsExported jest jedynie polem formularza; brak historii paczek | Brak implementacji |
| SAL-I09 | Druk/PDF, obsługa płatności, harmonogram, korekta | Modele zawierają część pól i kolekcji | Nie znaleziono operacji realizujących proces | Model / brak implementacji |

Dowody: `Controllers/SalesOrdersController.cs:489-549`; `Engine/SalesInvoiceService.cs:35-136`; `Engine/NumberSequenceService.cs:61`; `Controllers/SalesInvoiceTablesController.cs`; `Views/SalesInvoiceTables/Details.cshtml`.

Projekt zamówienia kopiowany jest do pozycji planowanej faktury, ale nie do jej ProjectId w nagłówku. LineTypeId pozostaje domyślnym 0, choć jest wymaganym FK; UnitId i CurrencyCode są rzutowane z wartości nullable. Serwis nie aktualizuje ilości zafakturowanych ani statusu zamówienia. Warunek „istnieje jakakolwiek faktura” nie odróżnia roboczej, anulowanej i ostatecznej.

Istnieją też klasy CustInvoiceTable/CustInvoiceLine: zawierają inny model faktury, w tym dane adresowe, a część liczb ma typ float. Nie znaleziono używającego ich procesu ani jawnych DbSet tych klas w AppDbContext. Nie traktować ich jako działającego dziennika faktur.

Zgodnie z decyzją użytkownika docelowo analizujemy dokumenty robocze i eksport. Obecne nazwy Posted/TaxCompliance nie dowodzą istnienia księgowania ani integracji. KSeF nie należy do zakresu projektu.

## 6. Projekt jako wspólny kontekst

| ID | Ekran / operacja | Reguły odczytane z kodu | Tabele / zmiana stanu / wynik | Ocena |
|---|---|---|---|---|
| PRJ-01 | `/ProjTables`, Index | Filtry statusu, klienta, kierownika; mapowanie ProjectTo | ProjTable i słowniki | Kod operacji; pola nazw klienta/dostawcy/kierownika zawierają identyfikatory zamiast nazw |
| PRJ-02 | `/ProjTables/Create`, POST | ModelState; unikalna nazwa sprawdzana odczytem; numer PRJ dla ESL i użytkownika 666; kontrola numeru | INSERT ProjTable; autor zapisany jako string „666” | Częściowy: wymagany ProjId powstaje po walidacji, stały kontekst, brak gwarancji unikalności w bazie dla tej reguły |
| PRJ-03 | `/ProjTables/Details/{id}` | Odczyt klienta, dostawcy, kierownika, typu, statusu, fazy, ryzyka, zamówień i aktywności | ProjTable → SalesOrder i ProjActivity | Częściowy: zakupy/produkcja/praca nie są zbierane na karcie |
| PRJ-04 | Edit, POST | Mapowanie VM; ModifiedDate=UTC; CreatedDate nadpisywane nowszą datą; ModifiedBy to literal „User.Identity?.Name” | UPDATE ProjTable | Częściowy: błędna historia autorstwa i daty utworzenia |
| PRJ-05 | Delete, POST | Blokada usunięcia tylko przy istniejących SalesOrders | DELETE ProjTable | Częściowy: pozostałe dokumenty nie są jawnie weryfikowane |
| PRJ-06 | Rejestr powiązań ProjectDocumentRelation | Model zawiera typ, id dokumentu, rolę, daty i status | FK do ProjTable i DocumentType; brak FK do wskazanego dokumentu | Model; nie znaleziono operacji automatycznego utrzymania rejestru |
| PRJ-07 | Budżet, koszty, czas, bilans realizacji | Pola BudgetAmount/ActualAmount oraz zakładki w UI | Brak wykrytej kalkulacji kosztów i czasu; część zawartości zakładek zakomentowana | Model / fragment UI |

Dowody: `Controllers/ProjTablesController.cs:32,94,226,351,397`; `Mapping/MappingProfile.cs`; `Views/ProjTables/Details.cshtml:90`; `Models/ProjectDocumentRelation.cs`.

## 7. Zakupy, produkcja, praca i magazyn

| ID | Proces / ekran | Istniejąca obsługa | Dane i integralność | Ocena |
|---|---|---|---|---|
| PUR-01 | `/VendTables` | CRUD dostawcy; POST LoadData z filtrem/sortowaniem/stronicowaniem | VendTable; dynamiczna nazwa sortowanego pola z żądania; liczba wszystkich rekordów liczona po filtrze | Kod operacji; brak pełnej walidacji żądania listy |
| PUR-02 | `/PurchOrders` | CRUD samego nagłówka; numer, dostawca, projekt i status wpisywane jako pola | PurchOrder; ProjId/VendId są polami, brak jawnego mapowania relacji w sekcji EF | Częściowy |
| PUR-03 | Pozycje, potwierdzenie, przyjęcie, powiązanie ze sprzedażą | Nie znaleziono kontrolera/serwisu pozycji i operacji | PurchOrderLine ma PurchOrderId, RefSalesOrderLine, QtyOrdered/QtyRecieved jako float, ItemId jako int; brak jawnych FK w konfiguracji | Model |
| MFG-01 | Zlecenie produkcyjne | Nie znaleziono kontrolera, widoków lub serwisu | ProdOrder ma SalesOrderId/SalesOrderLineId; konfiguracja nie definiuje FK tych pól do sprzedaży | Model |
| MFG-02 | Operacje, komponenty i realizacja | Modele ProdOrderLine, ProdOrderComponent, ProdIssue/Line, ProdTran, BOM, Route i WorkCenter | ProdOrderId w operacjach/komponentach jest string, w WorkCard odwołanie do RecId ma long; nie ma pełnego łańcucha jawnych FK | Model |
| WRK-01 | Zlecenie pracy / karta pracy | WorkCard, operacje, materiały, przestoje, kontrola jakości, historia statusów | FK WorkCard → ProdOrder i ProdOrderLine; brak procedur start/stop/raportowanie/akceptacja czasu | Model; znaczenie zlecenia pracy wymaga ustalenia |
| INV-01 | `/InventTables` | Kartoteka: CRUD, filtry dostawcy/grupy/aktywności, powiązane zamówienia | InventTable, słowniki; ToggleStatus zapisuje AuditLog z zastępczymi autorami | Kod operacji; ToggleStatus nie kończy obsługi brakującego rekordu |
| INV-02 | Stany, ruchy, rezerwacje, wydania i wycena | Nie znaleziono obsługującego procesu | Są modele wymiarów magazynowych, partii, lokalizacji itp. | Model, brak procesu operacyjnego |
| AUX-01 | Umowy sprzedaży | Modele SalesAgreementTable/Line/Status i FK | Brak kontrolera i procesu realizacji umowy | Model |
| AUX-02 | Kadry i zasoby | Employee, kontrakty, umiejętności, działy, stanowiska | Brak procesu kadrowego w kontrolerach analizowanej aplikacji | Model; poza głównym zakresem |

Dowody: `Controllers/PurchOrdersController.cs`, `Controllers/VendTablesController.cs`, `Controllers/InventTablesController.cs`; `Models/PurchOrder*.cs`, `Models/ProdOrder*.cs`, `Models/WorkCard*.cs`; sekcje tych encji w `Models/AppDbContext.cs`.

## 8. Funkcje przekrojowe i administracja

| ID | Ekran / operacja | Istniejący przebieg | Ocena |
|---|---|---|---|
| SYS-01 | `/Account/Login`, POST | FindByName, wymóg EmailConfirmed, kontrola blokady, PasswordSignInAsync z lockoutOnFailure; LocalRedirect | Kod operacji; nie testowano sesji i czasu blokady |
| SYS-02 | `/Account/Logout`, POST | SignOutAsync, CSRF, powrót do logowania | Kod operacji |
| SYS-03 | `/User` | Lista kont i ról; Create/AjaxCreate; AssignRole usuwa wszystkie role i przypisuje wskazaną; DeleteUser; ToggleLockout; ResetPassword | Kod operacji z krytycznym brakiem autoryzacji i CSRF po stronie akcji POST |
| SYS-04 | `/Admin/Roles` | CRUD ról przez RoleManager; wymóg Admin, CSRF dla zapisów | Kod operacji; role są globalne |
| SYS-05 | Zagnieżdżony UsersController | ManageRoles, rola Administrator, inne typy UserManager niż zarejestrowane | Fragment nie stanowi działającej alternatywy dla otwartego UserController |
| SYS-06 | Numeracja | GetNextNumberAsync(code,company,user): Serializable, reset roczny UTC, aktualizacja licznika i formatowanie | Częściowy: własna transakcja poza zapisem dokumentu, brak retry; wariant interfejsu niezaimplementowany |
| SYS-07 | Audyt | Middleware odczytuje claim, kontekst zapisuje pola IAuditableEntity; oddzielny AuditLog w ToggleStatus towaru | Częściowy: interfejs wdraża tylko CrmActivityTable; brak ogólnej historii zmian |
| SYS-08 | `/Logs` | CRUD tabeli Log, w tym edycja i usuwanie; brak znalezionych widoków Logs | Częściowy i niechroniony; nie jest to wiarygodny rejestr audytowy |
| SYS-09 | Menu | Layout pobiera aktywne MenuItems przez MenuService; filtruje po rolach; dodatkowe linki statyczne w _MenuPartial | Kod operacji; faktyczna struktura menu zależy od danych bazy |
| SYS-10 | Pulpit | Ostatnie zamówienia; GetEarningsData sumuje TotalAmount zamówień po miesiącu bez roku | Częściowy: nie jest to raport przychodów, łączy lata i nie rozdziela walut |
| SYS-11 | Wiadomości | MessageController, partial i MessageService | Demonstracyjne stałe liczniki; GetMessages rzuca NotImplementedException |
| SYS-12 | Spółki / przełączanie kontekstu | CompanyInfo, CompanyConfiguration i CompanyId w numeracji | Model; brak DataAreaId, członkostwa użytkownika i izolacji dokumentów |

Dowody: `Controllers/AccountController.cs`, `Controllers/UserController.cs`, `Controllers/RolesController.cs`, `Engine/NumberSequenceService.cs`, `Middleware/AuditMiddleware.cs`, `Models/Extensions/AppDbContext.Extensions.cs`, `Controllers/HomeController.cs`, `Engine/MessageService.cs`, `Services/Navigation/MenuService.cs`.

Ważne: `_SidebarMenu.cshtml` zawiera wiele przykładowych adresów nieodpowiadających kontrolerom (np. ProductionOrders, Projects), ale aktywny layout renderuje `_MenuPartial`. Nie użyto tego przykładowego menu jako dowodu dostępności modułów ani jako dowodu uszkodzenia aktywnej nawigacji. Zagnieżdżone klasy kontrolerów nie są standardowo odkrywane przez MVC; nie znaleziono własnego mechanizmu zmieniającego tę regułę.

## 9. Mapa istniejących powiązań dokumentów

| Powiązanie | Stan modelu / konfiguracji | Czy utrzymywane operacją biznesową? |
|---|---|---|
| Lead → klient | ConvertedToCustId i FK | Nie znaleziono konwersji |
| Lead/klient → szansa | FK w CrmOpportunityTable | Nie znaleziono procesu szans |
| Szansa → oferta | Brak jawnego odnośnika | Nie |
| Oferta → projekt | ProjectId → ProjTable | Wybór z formularza, bez wymogu spójności procesu |
| Oferta → zamówienie | SalesQuotationTable.SalesOrderId → SalesOrder; relacja wiele ofert do zamówienia | Brak konwersji |
| Pozycja zamówienia → pozycja oferty | QuotationLineId i FK | Brak kodu kopiowania/ustawiania podczas konwersji |
| Zamówienie → projekt | ProjId i FK | Ręczny wybór/edycja |
| Faktura → zamówienie | SalesOrderId i FK | Próbuje ustawiać zablokowany serwis |
| Pozycja faktury → pozycja zamówienia | SalesOrderLineId i FK | Próbuje ustawiać zablokowany serwis |
| Faktura → projekt | ProjectId w nagłówku i pozycji, FK | Serwis ustawia tylko projekt pozycji |
| Zakup → projekt / dostawca | Pola ProjId i VendId, brak jawnych relacji w mapowaniu nagłówka | Ręczne wartości formularza |
| Pozycja zakupu → sprzedaż / zakup | RefSalesOrderLine i PurchOrderId, bez jawnych FK | Brak operacji pozycji |
| Produkcja → zamówienie / pozycja | Pola SalesOrderId i SalesOrderLineId, bez jawnych FK w konfiguracji | Brak generowania |
| Praca → produkcja / operacja | WorkCard ma FK do ProdOrder i ProdOrderLine | Brak operacji procesu |
| Projekt → ogólny dokument | ProjectDocumentRelation: DocumentType + DocumentId | Brak aktualizacji rejestru; nie gwarantuje istnienia dokumentu |

## 10. Stan gotowości do kolejnego etapu

Materiał wystarcza do projektowania procesów docelowych, ale nie uzasadnia uznania obecnego ERP za gotowy operacyjnie. W kolejnym etapie należy określić reguły i stany dla wykrytych luk. Istniejące CRUD można potraktować jako materiał wejściowy dla ekranów; modeli i statusów nie należy automatycznie uznawać za docelowy kontrakt.

Do rozmowy biznesowej pozostają: moment utworzenia projektu, dopuszczalne dokumenty bez projektu, kardynalności konwersji, częściowe realizacje, zasady rabatów/VAT/zaokrągleń, znaczenie zlecenia pracy oraz kontrakt eksportu. Są to decyzje etapu 2, nie braki do zgadywania w mapie stanu obecnego.

Szczegóły usterek, priorytetów i weryfikacji: [03-audyt-kodu.md](03-audyt-kodu.md). Uzgodniony zakres produktu: [01-analiza-projektu.md](01-analiza-projektu.md).
