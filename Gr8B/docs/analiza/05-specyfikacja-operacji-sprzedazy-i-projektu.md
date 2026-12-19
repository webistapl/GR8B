# Gr8B — specyfikacja operacji sprzedaży, projektu i rozliczenia

Data: 12 grudnia 2026. Wersja 0.2. Etap 2 — uszczegółowienie procesów do backlogu.

Podstawa: [procesy docelowe i decyzje D01–D16](04-procesy-docelowe-AX2012.md). Użytkownik zaakceptował P01–P05: pojedyncze zamówienie z wersji oferty, zamówienia ręczne, pojedyncze zamówienie na dokument roboczy, kolejność rabatów i brak obowiązkowej drugiej osoby. P06–P09 pozostają zależnościami wskazanych prac. Szczegóły formularzy i komunikatów są propozycją realizacji uzgodnionych reguł.

## 1. Zakres i granice decyzji

Ten dokument uszczegóławia część niezależną od liczby zamówień tworzonych z oferty: potwierdzenie zamówienia z projektem, realizację częściową, zajęcie wykonanych ilości przez dokument roboczy, eksport do Optimy i karty wykonania pracy.

| Zależność | Co można opisać już teraz | Co pozostaje warunkowe |
|---|---|---|
| P01/P02 — oferta i zamówienie ręczne | Uzgodnione: jedno zamówienie z wersji oferty i dopuszczona ścieżka ręczna | Brak otwartej decyzji kardynalności |
| P03 — dokumenty zbiorcze | Uzgodnione: jeden dokument z jednego zamówienia; wiele dostaw dozwolone | Wiele zamówień na dokument poza MVP |
| P04/P06 — kalkulacja | Uzgodniona kolejność rabatów, snapshot i sumy serwerowe | Precyzja i profil zaokrągleń zgodny z Optimą |
| P05 — rozdział odpowiedzialności | Uzgodnione: oddzielne prawa, ta sama osoba dozwolona | Konfiguracja konkretnych użytkowników |
| P07 — kontrakt Optimy | Paczka, śledzenie wyniku, brak podwójnego dokumentu w Gr8B | Format pliku, sposób importu, numeracja i potwierdzanie duplikatów po stronie Optimy |
| P08 — koszty pracy/produkcji | Ilości, czas i źródła wykonania | Stawki, wycena i obliczanie marży |

Zależne story otrzymają jawne warunki gotowości. W MVP zatwierdzamy jeden dokument roboczy wyłącznie w obrębie jednego zamówienia; obsługa zbiorcza wielu zamówień wymaga przyszłej zmiany zakresu.

## 2. Pojęcia i odpowiedzialność danych

| Pojęcie | Znaczenie |
|---|---|
| Zamówienie robocze | Edytowalny dokument przed potwierdzeniem warunków |
| Potwierdzenie zamówienia | Utrwalona wersja uzgodnionych warunków, z własną datą, autorem i pozycjami |
| Projekt realizacyjny | Spółkowy kontekst klienta, zamówień i zleceń realizacji; nie jest zamiennikiem zamówienia |
| Potwierdzenie realizacji | Dziennik faktycznej dostawy klientowi lub zaakceptowanego wykonania usługi |
| Alokacja rozliczenia | Powiązanie określonej ilości realizacji z pozycją zatwierdzonego dokumentu roboczego |
| Dokument roboczy | Dane przygotowane do dalszego wystawienia/obsługi dokumentu w Optimie; nie jest potwierdzeniem faktury |
| Paczka eksportu | Niezmienny zestaw wersji dokumentów przeznaczonych do określonej spółki i profilu Optimy |
| Referencja zewnętrzna | Identyfikator/numer oraz stan dokumentu po stronie Optimy, z informacją o źródle potwierdzenia |
| Zlecenie pracy | Plan i polecenie wykonania zadania projektu, opcjonalnie operacji produkcji |
| Karta wykonania | Zapis faktycznej pracy do jednego zlecenia; akceptacja karty nie jest automatycznie dostawą usługi klientowi |

Zlecenie produkcji, przyjęcie od dostawcy i karta wykonania mogą być dowodami przygotowania realizacji. Jedynym źródłem ilości uprawniającej do rozliczenia sprzedaży jest zaakceptowane potwierdzenie realizacji. Dla towaru i usługi używa ono innych danych dowodowych, ale tej samej zasady ilościowej.

## 3. Zasady ekranów operacji

Akcje uruchamiane z panelu karty dokumentu otwierają formularz operacji. Formularz pokazuje dokument i spółkę, dane do uzupełnienia, przewidywany skutek oraz podsumowanie przed wykonaniem. Po powodzeniu użytkownik otrzymuje odnośnik do dziennika/wyniku.

Przy błędzie walidacji zachowuje poprawne dane i wskazuje konkretne pole albo pozycję. Przy konflikcie wersji pokazuje potrzebę odświeżenia i porównania; nie nadpisuje nowszych danych. Powtórzenie po utracie połączenia pozwala odzyskać wynik tej samej operacji. Szczegóły EF/SQL nie są komunikatami biznesowymi.

Wersja dokumentu, autor, spółka, stan operacji i wyliczone sumy pochodzą z serwera. Dostępność przycisku jest podpowiedzią UI; serwer zawsze sprawdza aktualny stan, uprawnienie i zakres spółki.

## 4. OP-01 — wybierz aktywną spółkę

**Użytkownik:** osoba mająca członkostwo w co najmniej jednej spółce. **Wejście:** żądana spółka z listy dozwolonych. **Wynik:** widoczny, zweryfikowany kontekst pracy.

Przełączenie ładuje listy i słowniki właściwe dla spółki. Otwarty formularz zachowuje kontekst spółki, w której powstał; nie zapisuje się po cichu w nowej spółce. Dla pracy w dwóch kartach przeglądarki wybór spółki i dokumentu jest sprawdzany na każdym żądaniu. Zmiana kontekstu w jednej karcie nie może zamienić spółki danych drugiej.

Gdy cofnięto członkostwo, kolejna operacja zostaje odrzucona. Uprawnienie do globalnej administracji nie oznacza domyślnego dostępu do wszystkich dokumentów spółek. Zadania w tle i paczki eksportu mają własny jawny kontekst.

**Scenariusz:** użytkownik otwiera zamówienie spółki A, przełącza drugą kartę na B, a następnie zapisuje formularz A. Możliwy jest poprawny zapis w A z ważnym uprawnieniem albo czytelna odmowa/konieczność odświeżenia; nigdy zapis A jako dokumentu B.

## 5. OP-02 — potwierdź zamówienie i powiąż projekt

### Dane formularza

| Pole | Źródło / walidacja |
|---|---|
| Numer i wersja zamówienia | Tylko do odczytu; aktualna wersja wymagana przy wykonaniu |
| Spółka i klient | Tylko do odczytu z zamówienia |
| Data potwierdzenia | Jawna data biznesowa; osobno czas wykonania operacji |
| Projekt | Wybierz istniejący albo Utwórz nowy |
| Istniejący projekt | Ta sama spółka i klient, faza dopuszczająca nowe zamówienia |
| Nowy projekt | Nazwa, kierownik, terminy i waluta raportowa; dane domyślne pokazane użytkownikowi |
| Podsumowanie pozycji | Ilości, jednostki, terminy, wartości według profilu kalkulacji |
| Uwagi potwierdzenia | Opcjonalne; przechowywane w dzienniku |

### Warunki wykonania

Zamówienie ma co najmniej jedną poprawną pozycję i klienta dopuszczonego do sprzedaży. Towary/usługi, jednostki i warunki są poprawne dla spółki. Waluta i dane wymagane do potwierdzenia są kompletne. Projekt wstrzymany/zamknięty nie jest oferowany jako zwykły cel nowego zamówienia; zasady wyjątków wymagają jawnego uprawnienia.

### Wynik

W jednym zatwierdzeniu powstaje powiązanie zamówienia z projektem i dziennik potwierdzenia. Jeżeli wybrano nowy projekt, powstaje również jego kartoteka i numer. Dziennik przechowuje potwierdzone pozycje i warunki; późniejsza edycja kartotek nie zmienia jego treści.

Projektu nie tworzy się po samym otwarciu formularza ani w osobnym, wcześniejszym zapisie bez zakończenia operacji. Niepowodzenie potwierdzenia nie pozostawia projektu utworzonego wyłącznie na potrzeby nieudanej operacji. Numery mogą mieć luki zgodnie z kontraktem numeracji; nie są ponownie wykorzystywane.

Po potwierdzeniu dostępne są planowanie zakupów/produkcji/pracy oraz rejestrowanie realizacji. Późniejsze potwierdzenie zmienionych warunków tworzy nową wersję dziennika i zachowuje ten sam projekt, o ile nie ma osobno dopuszczonej operacji przeniesienia. MVP nie przewiduje swobodnego przenoszenia wykonanej sprzedaży do innego projektu.

### Scenariusze

- **OP02-A:** poprawne zamówienie bez projektu, wybór Nowy → jeden projekt i jedno potwierdzenie, wspólne powiązanie widoczne na kartach.
- **OP02-B:** wybór projektu tego samego klienta i spółki → brak nowego projektu, kolejne zamówienie dołącza do istniejącego.
- **OP02-C:** podstawiony identyfikator projektu innej spółki/klienta → odmowa, bez częściowych zapisów.
- **OP02-D:** zmiana pozycji przez drugiego użytkownika po otwarciu formularza → konflikt wersji, bez potwierdzania starego podsumowania.
- **OP02-E:** utrata odpowiedzi po poprawnym zapisie i ponowienie → odnaleziony wynik, bez duplikatu projektu i dziennika.

## 6. OP-03 — potwierdź częściową dostawę lub wykonanie

**Wejście:** potwierdzone zamówienie z projektem; wybrane otwarte pozycje. **Wykonawca:** użytkownik z uprawnieniem potwierdzania realizacji w tej spółce/projekcie.

Formularz pokazuje dla każdej pozycji ilość zamówioną, anulowaną, zaakceptowaną i pozostałą. Użytkownik podaje ilość aktualnego wykonania, datę i uwagi. Towar: miejsce/odbiorca dostawy i odnośnik do dowodu. Usługa: opis wykonanego zakresu, osoba akceptująca i opcjonalny protokół/karty wykonania. Czy załącznik jest obowiązkowy dla danej kategorii pozostaje parametrem do uzgodnienia.

Przyjmowana ilość jest dodatnia, w jednostce zamówienia i nie większa od pozostającej. Konwersje jednostek nie są dorozumiane; jeśli zostaną dopuszczone, wymagają jawnego przelicznika utrwalonego na dokumencie. Błędne pozycje blokują całe zatwierdzenie — nie zapisujemy nieoczekiwanej części wybranych pozycji.

Wynikiem jest dziennik realizacji z pozycjami źródłowymi i aktualizacja widoku realizacji zamówienia. Ceny sprzedaży nie wynikają z kosztu zakupu ani z czasu pracy. Sama dostawa nie tworzy automatycznie dokumentu roboczego i nie oznacza eksportu.

- **OP03-A:** zamówiono 10, wykonano 0, potwierdzono 4 → pozostało 6, dostępne do rozliczenia 4.
- **OP03-B:** po wykonaniu 4 próba dodatkowych 7 → odmowa; wartości pozostają 4 i 6.
- **OP03-C:** zakończono produkcję 10, brak potwierdzenia dostawy → dostępne do rozliczenia 0.
- **OP03-D:** zaakceptowano kartę na 8 godzin, brak akceptacji usługi → sama karta nie zwiększa ilości usługi do rozliczenia.
- **OP03-E:** równoległe próby potwierdzenia 4 i 4 przy pozostałych 6 → najwyżej jedna pełna operacja odnosi sukces; druga musi zostać sprawdzona na aktualnej reszcie.

## 7. OP-04 — anuluj niewykonaną resztę zamówienia

Akcja dotyczy niewykonanej ilości, nie usuwa potwierdzeń, dokumentów roboczych ani historii. Użytkownik podaje pozycję, ilość i powód. System pokazuje powiązane otwarte zamówienia zakupu i zlecenia realizacyjne.

Proponowana reguła bezpieczeństwa procesu: jeśli anulowana ilość nadal ma czynne przypisania realizacyjne, operacja wymaga wcześniejszego zamknięcia/redukcji tych przypisań albo jawnej decyzji kierownika o ich dalszym przeznaczeniu. Nie anulujemy automatycznie zakupu już potwierdzonego dostawcy ani rozpoczętej pracy.

Przykład: zamówiono 10, zaakceptowano 4, anulowano pozostałe 6. Realizacja nie ma już otwartej reszty; 4 wykonane sztuki nadal wymagają rozliczenia. Projekt pokazuje sprzedaż zrealizowaną i anulowaną oddzielnie. Nie prezentuje anulowanych 6 jako dostarczonych.

## 8. OP-05 — odwróć błędne potwierdzenie realizacji

Uprawniona osoba wybiera wpis źródłowy, ilość i powód. Powstaje wpis odwracający z referencją do oryginału; oryginalnego dziennika nie można edytować. Suma odwróceń nie przekracza ważnej ilości wpisu źródłowego.

Nie można odwrócić ilości zajętej przez zatwierdzony dokument roboczy. Najpierw należy przeprowadzić dopuszczalną procedurę anulowania/zastąpienia rozliczenia, z uwzględnieniem stanu eksportu i informacji z Optimy. Formalny zwrot lub korekta zewnętrznej faktury pozostają odrębnymi procesami.

Przykład: zaakceptowano 4, dokument roboczy zajmuje 2 → bez zmiany rozliczenia można odwrócić najwyżej 2. Po odwróceniu pozostaje 2 zaakceptowane i 2 zajęte; dostępne do nowego rozliczenia 0.

## 9. OP-06 — przygotuj dokument roboczy z realizacji

Formularz uruchamiany z zamówienia, projektu lub listy realizacji. Pokazuje wyłącznie dane dostępne w aktywnej spółce. Wybiera się zaakceptowane dostawy/wykonania i ilości do rozliczenia; każda pozycja zachowuje odniesienie do pozycji zamówienia i wpisów realizacji.

Szkic przechowuje wybrany zakres, proponowane daty i uwagi. Kwoty pochodzą z warunków potwierdzonej sprzedaży, według profilu kalkulacji. Nie można ręcznie nadpisać sumy brutto i ominąć przeliczenia. Zmiana warunków handlowych wymaga uprawnionej operacji źródłowej; nie następuje ukrycie w eksporcie.

Utworzenie szkicu **nie zajmuje** ilości do rozliczenia. Wartość dostępna w szkicu jest informacją aktualną na czas odczytu; przy zatwierdzeniu będzie sprawdzona ponownie. UI pokazuje, że szkic nie gwarantuje wyłączności.

Zgodnie z D14 dokument obejmuje jedno zamówienie, jednego klienta, projekt, spółkę i walutę; może obejmować wiele realizacji tego zamówienia. Łączenie różnych zamówień jest odrzucane.

## 10. OP-07 — zatwierdź dokument roboczy do eksportu

### Walidacja

Uprawnienie zatwierdzającego, aktualna wersja szkicu, status każdej realizacji, ilość dostępna, zgodność źródeł i dane stron są sprawdzane ponownie. Zgodnie z D16 ta sama osoba może potwierdzić realizację i zatwierdzić dokument, jeśli ma oba oddzielne prawa. Nie wprowadzamy obowiązkowego ograniczenia drugiej osoby.

Wymagana jest spójna kalkulacja netto/podatku/brutto i komplet pól wymaganych przez uzgodniony profil eksportu. Brak danych lub mapowania nie może być zastąpiony identyfikatorem 0, domyślną grupą podatkową 1 albo kursem 1 bez uzasadnienia walutowego.

### Zatwierdzenie

Operacja atomowo utrwala snapshot treści i kwot, datę, autora, wersję, numer dokumentu oraz alokacje ilości z realizacji. Od tego momentu pozycje są zajęte do rozliczenia, nawet jeśli plik nie powstał albo został odrzucony. Treść zatwierdzonego dokumentu jest tylko do odczytu.

Dokument zachowuje uprawnienie do anulowania jedynie zgodnie ze stanem eksportu. Anulowanie szkicu i anulowanie zatwierdzonego dokumentu są odrębnymi operacjami. Błąd mapowania po eksporcie nie jest powodem do cichej edycji snapshotu — należy ustalić, czy poprawiany jest adapter/mapowanie, czy potrzebny jest dokument zastępujący.

- **OP07-A:** dostępne 4, zatwierdzenie 2 → zajęte 2, dostępne 2.
- **OP07-B:** dwa szkice po 4 na dostępne 4 → pierwsze zatwierdzenie zajmuje 4, drugie otrzymuje konflikt, bez częściowych alokacji.
- **OP07-C:** zmiana adresu klienta po zatwierdzeniu → treść zatwierdzonego dokumentu i plik z tej wersji nie zmieniają się.
- **OP07-D:** brak danych wymaganych przez profil → odmowa zatwierdzenia, bez zajęcia ilości.
- **OP07-E:** odmowa importu w Optimie → ilość pozostaje zajęta aż do kontrolowanego zakończenia/zastąpienia dokumentu.

## 11. OP-08 — utwórz i udostępnij paczkę eksportu

Operator wybiera zatwierdzone dokumenty z tej samej spółki, odbiorcę Optima i wersję profilu. Proponowana reguła: jeden dokument może mieć jedną czynną tożsamość eksportu, a kolejne próby są próbami przekazania tego samego wyniku. Nie wolno umieścić go równolegle w dwóch niezależnych paczkach przeznaczonych do ponownego utworzenia dokumentu w Optimie.

Paczka zawiera spółkę, identyfikator odbiorcy, wersję profilu, listę identyfikatorów i wersji dokumentów oraz sumy kontrolne plików. Manifest nie zastępuje wymaganego formatu Optimy. Dane klientów i towarów pochodzą ze snapshotów oraz zatwierdzonego mapowania profilu, nie z dowolnej aktualnej kartoteki.

Przy niepowodzeniu generowania nie udostępnia się niepełnej paczki jako poprawnego eksportu. Użytkownik widzi błąd i może wznowić operację. Dla pliku wygenerowanego poprawnie ponowne pobranie ma tę samą zawartość i identyfikator. Zmiana wersji profilu nie może po cichu zamienić treści paczki, którą już przekazano.

Przed rozpoczęciem wydawania pliku należy trwale odnotować, że mógł zostać udostępniony. Zerwane pobieranie nie dowodzi, że odbiorca nie uzyskał pliku. Od tej chwili lokalne anulowanie nie zwalnia ilości bez wyjaśnienia losu importu. Sama informacja „plik pobrany” nie potwierdza jego wczytania.

**Zależność P07:** dokładny format, sposób przenoszenia identyfikatora ERP, rodzaj dokumentu i bufor/ostateczny dokument po stronie Optimy muszą zostać zweryfikowane przed implementacją adaptera. Nie zapisujemy bezpośrednio do tabel Optimy. Uzgodniony zakres nie obejmuje KSeF.

## 12. OP-09 — zapisz wynik importu w Optimie

Wynik zapisuje się per dokument, nie tylko per paczka. Uprawniony operator lub potwierdzony interfejs podaje: stan, identyfikator odbiorcy, czas, numer/identyfikator zewnętrzny jeśli istnieje, przyczynę błędu i referencję do dowodu.

| Wynik | Skutek w Gr8B |
|---|---|
| Import potwierdzony | Zapis referencji zewnętrznej; niezmienna treść i zajęte ilości |
| Odrzucony | Błąd z przyczyną; dokument nadal zajmuje ilości, oczekuje poprawnego rozwiązania |
| Nieznany / wymaga wyjaśnienia | Blokada niezależnego ponownego utworzenia; dopuszczalne uzgodnienie i ponowne udostępnienie tej samej tożsamości według procedury odbiorcy |

Potwierdzenie importu do bufora nie oznacza faktury ostatecznej. Jeżeli numer finalnej faktury powstaje później, zapisuje się odrębną informację o jej wystawieniu; brak takiej informacji nie jest zgadywany na podstawie daty pliku. Zaksięgowanie i płatność również nie wynikają z importu.

Przy częściowym imporcie paczki dokumenty przyjęte zachowują swój wynik, a odrzucone wymagają osobnej obsługi. Nie wolno oznaczyć całej paczki jako zaimportowanej po przyjęciu jednego elementu. Ręczna zmiana wcześniej potwierdzonego wyniku wymaga powodu i historii, bez usuwania poprzedniej informacji.

Ochrona przed duplikatem po stronie Optimy pozostaje częścią P07. Gr8B gwarantuje własną tożsamość dokumentu i prób; nie może sam zagwarantować zachowania ręcznego importu w zewnętrznym programie.

## 13. OP-10 — anuluj lub zastąp zatwierdzony dokument roboczy

| Stan przekazania | Proponowana reguła |
|---|---|
| Brak paczki | Uprawnione anulowanie z powodem zwalnia alokacje; numer i snapshot pozostają w historii |
| Paczka wygenerowana, na pewno nieudostępniona | Najpierw unieważnić możliwość wydania tej paczki; anulowanie i zwolnienie alokacji muszą być spójne |
| Plik mógł zostać udostępniony | Nie zwalniać automatycznie; wymagany udokumentowany brak importu i unieważnienie czynnej próby przekazania |
| Wynik nieznany | Stan Wymaga wyjaśnienia, bez nowego niezależnego rozliczenia tych samych ilości |
| Import potwierdzony | Brak zwykłego lokalnego anulowania; rozstrzygnięcie po stronie księgowości i odrębna procedura korekty/zastąpienia |

Dokument zastępujący wskazuje oryginał. Ten sam zakres realizacji nie może być jednocześnie zajęty przez oryginał i zastępstwo. Operacja zmienia alokacje dopiero w bezpiecznym, potwierdzonym punkcie procesu. Dla zaimportowanego dokumentu nie tworzy się automatycznie „drugiej faktury”, by obejść błąd pierwszej.

Pełna obsługa formalnych korekt w Gr8B pozostaje poza MVP. Minimalna obsługa wyjątków musi jednak zachować ślad uzgodnienia i zapobiec podwójnemu rozliczeniu. Jej szczegółowy kontrakt zależy od P07.

## 14. OP-11 — zleć pracę i zaakceptuj kartę wykonania

### Zlecenie pracy

Kierownik wskazuje projekt, nazwę zadania, zakres, terminy, odpowiedzialnego/zespół i plan czasu. Opcjonalnie wiąże zlecenie z pozycją sprzedaży lub operacją produkcji. Źródła muszą należeć do tej samej spółki i projektu. Zlecenie samodzielne jest dozwolone bez zlecenia produkcyjnego.

Zwolnienie do wykonania wymaga uprawnienia i poprawnych danych. Wstrzymanie blokuje nowe wykonanie od chwili skutecznego wstrzymania, zachowując możliwość rozliczenia już wykonanych wpisów przez kierownika. Zamknięcie kontroluje niezaakceptowane karty i pozostały zakres. Powód wymagany dla anulowania niewykonanej części.

### Karta wykonania

Wykonawca wybiera dostępne mu zwolnione zlecenie i rejestruje datę pracy, czas trwania, ilość/jednostkę, wynik oraz komentarz. W MVP można użyć jawnego czasu trwania; dokładny tryb rejestratora i obsługa przedziałów pozostają P08. Przypisanie wykonawcy i autora wpisu jest rozdzielone, jeżeli kierownik wpisuje dane za pracownika.

Przekazanie blokuje zwykłą edycję i kieruje kartę do akceptacji. Akceptujący może zaakceptować albo odrzucić z powodem; nie zmienia po cichu wpisanego czasu. Zaakceptowana karta jest źródłem zatwierdzonego wykonania pracy. Poprawka powstaje przez jawne odwrócenie i nowy wpis z zachowaniem historii.

- **OP11-A:** samodzielne zadanie projektu z dwiema kartami 2h i 3h → 5h zaakceptowanej pracy, bez obowiązku zlecenia produkcji.
- **OP11-B:** karta do operacji produkcji → praca zliczona raz przez właściwe powiązanie; nie tworzy drugiego niezależnego wykonania projektu.
- **OP11-C:** karta odrzucona → niewliczana do zaakceptowanego czasu i ilości, dostępna do poprawy zgodnie z historią.
- **OP11-D:** korekta zaakceptowanej karty → oryginał pozostaje, wynik netto uwzględnia odwrócenie i nowy wpis.
- **OP11-E:** zaakceptowana karta usługi → nie tworzy automatycznie dokumentu roboczego; nadal potrzebna jest właściwa akceptacja realizacji sprzedaży.

Stawka kosztu pracy i jej wersja, miejsce powstawania kosztu oraz zasady przenoszenia do projektu pozostają P08. Nie utożsamiamy zaakceptowanych godzin z kwotą przychodu ani z kosztem księgowym.

## 15. Macierz uprawnień do uzgodnienia

Nazwy to prawa do operacji, nie gotowe techniczne role Identity. Prawa obowiązują w spółce; zakres projektów/przypisań może je dodatkowo zawężać.

| Prawo | Chroniona operacja | Przykładowy właściciel biznesowy |
|---|---|---|
| SalesOrder.Maintain | Edycja roboczego zamówienia | Handlowiec |
| SalesOrder.Confirm | Potwierdzenie warunków i projektu | Uprawniony handlowiec / kierownik |
| Project.Maintain | Utrzymanie kartoteki i faz projektu | Kierownik projektu |
| Project.CloseWithException | Zamknięcie projektu mimo otwartych części (z obowiązkowym powodem); osobne od Project.Maintain — decyzja właściciela procesu, TSK-030 | Kierownik / właściciel procesu |
| SalesFulfillment.Confirm | Potwierdzenie dostawy/wykonania | Kierownik / operator realizacji |
| SalesFulfillment.Reverse | Odwrócenie błędnego wykonania | Kierownik |
| SalesProposal.Prepare | Szkic dokumentu roboczego | Osoba rozliczająca |
| SalesProposal.Approve | Zatwierdzenie i zajęcie ilości | Osoba zatwierdzająca |
| SalesProposal.Cancel | Kontrolowane anulowanie | Osoba zatwierdzająca / kierownik |
| AccountingExport.Create | Utworzenie paczki | Operator eksportu |
| AccountingExport.Download | Dostęp do plików konkretnej spółki | Operator eksportu |
| AccountingExport.Reconcile | Zapis wyniku i wyjaśnienia importu | Operator księgowości |
| WorkOrder.Release | Zwolnienie zakresu do pracy | Kierownik |
| WorkExecution.Submit | Przekazanie karty wykonania | Wykonawca |
| WorkExecution.Approve | Akceptacja pracy | Kierownik / uprawniony akceptujący |

Rola Admin nie jest obejściem reguł dokumentu ani ilości. Przydział praw konkretnym osobom konfiguruje administrator; D16 dopuszcza łączenie odpowiedzialności. Odczyt listy nie uprawnia do eksportu całej bazy klientów ani do pobrania plików innej spółki.

## 16. Przykład kontrolny przechodzący przez cały uzgodniony zakres

Przykład ilościowy, niezależny od P04/P06; kwoty określi zatwierdzony profil kalkulacji.

1. W spółce A powstaje zamówienie klienta K na 10 sztuk wyrobu i 1 jednostkę usługi montażu. Do potwierdzenia projekt może być pusty.
2. Potwierdzenie tworzy projekt P dla K w A. Drugie zamówienie K może użyć P; projekt klienta L lub spółki B nie jest dopuszczony.
3. Powstają zlecenie produkcyjne i samodzielne zlecenie montażu. Karty wykonania i przyjęcie zakupów nie zmieniają same z siebie ilości rozliczalnej sprzedaży.
4. Uprawniony operator potwierdza dostawę 4 sztuk. Dla wyrobu: zaakceptowane 4, zajęte 0, dostępne 4. Usługa nadal dostępne 0.
5. Dokument roboczy R1 zatwierdzono na 2 sztuki. Zajęte 2, dostępne 2. Szkic R2 na 3 nie przechodzi zatwierdzenia; szkic na 2 może je przejść.
6. Po potwierdzeniu dalszej dostawy 6 sztuk łącznie zaakceptowane wynosi 10. Jeżeli zatwierdzono tylko R1 na 2, dostępne wynosi 8.
7. Po akceptacji montażu dopiero usługa uzyskuje dostępne 1. Dokumentowanie usługi jest niezależne od dostaw wyrobu.
8. Paczka z R1 zostaje pobrana. W Gr8B nie powstaje informacja o wystawionej fakturze ani automatyczne zwolnienie ilości przy błędzie pobierania.
9. Operator potwierdza import R1 w Optimie. Referencja zewnętrzna jest związana z R1, a próba ponownego eksportu nie tworzy kolejnego dokumentu w Gr8B.
10. Projekt pokazuje historię obu zamówień i realizacji, ilości nierozliczone oraz stan eksportu. Nie sumuje wartości oferty, zamówienia i R1 jako trzech przychodów.

## 17. Warunki przekazania do backlogu i Claude Code

Przed rozpisaniem implementacji konkretnej operacji należy wskazać: decyzje D i P, dane wejścia, prawa dostępu, dopuszczalne stany, wynik, scenariusze odrzucenia i dowody odbioru. Każda story ma mieć odnośnik do operacji OP i odpowiednich kryteriów, a nie ogólne polecenie „zrób moduł sprzedaży”.

Story niezależne od otwartych decyzji mogą być przygotowane do realizacji. Story zależne od P06/P07/P08/P09 mają jawny warunek gotowości; nie należy wypełniać go przypadkowym założeniem z istniejącego modelu. Kolejne ustalenia aktualizują wspólny rejestr decyzji i powiązane zgłoszenia.

W etapie 3 backlog rozdzieli fundament spółek/tożsamości, kolejne operacje procesu i integrację Optima. Ten dokument nie publikuje zgłoszeń, nie nadaje uprawnień zewnętrznych i nie zmienia kodu aplikacji.
