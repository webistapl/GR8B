# Gr8B — procesy docelowe w konwencji AX2012

Data: 12 grudnia 2026. Etap 2: uzgodnienie funkcjonalności. Wersja 0.2.

Status: główny proces i pakiet reguł P01–P05 zaakceptowane przez użytkownika. Pozostałe propozycje i zależności są oznaczone poniżej. Dokument stanowi podstawę specyfikacji i backlogu. Nie opisuje obecnego działania aplikacji — stan obecny jest w [mapie procesów](02-mapa-procesow-stan-obecny.md), a problemy kodu w [audycie](03-audyt-kodu.md).

Rozwinięcie uzgodnionego przebiegu, walidacje operacji i scenariusze odrzucenia: [05-specyfikacja-operacji-sprzedazy-i-projektu.md](05-specyfikacja-operacji-sprzedazy-i-projektu.md). Szczegóły pozostałe do ustalenia otrzymują jawne zadania decyzyjne w backlogu.

## 1. Rejestr uzgodnień

| ID | Decyzja | Status |
|---|---|---|
| D01 | Start z pustej bazy PostgreSQL, model utrzymywany Code First | Uzgodnione |
| D02 | Wiele spółek z oddzielnymi danymi i numeracją | Uzgodnione |
| D03 | Towary, usługi i wyroby produkowane na zamówienie | Uzgodnione |
| D04 | Szansa i oferta mogą być bez projektu; projekt obowiązkowy przy potwierdzeniu zamówienia | Uzgodnione |
| D05 | Przy potwierdzeniu można utworzyć projekt lub wybrać istniejący tego samego klienta i spółki; projekt może obejmować wiele zamówień | Uzgodnione |
| D06 | Realizacja częściowa i wiele dokumentów roboczych z jednego zamówienia | Uzgodnione |
| D07 | Dokument roboczy obejmuje wyłącznie potwierdzoną dostawę lub zaakceptowane wykonanie usługi | Uzgodnione |
| D08 | Zaliczki i rozliczenia przed wykonaniem są poza pierwszą wersją | Uzgodnione |
| D09 | Osobne zlecenie pracy oraz karty wykonania | Uzgodnione |
| D10 | Dokumenty robocze i eksport do księgowości; KSeF poza całym projektem | Uzgodnione |
| D11 | Pierwszy system odbiorczy eksportu: Comarch ERP Optima | Uzgodnione |
| D12 | Rozwój na Windows, następnie możliwość pracy na MacBooku M4; docelowo Docker na VPS OVH | Uzgodnione wymaganie środowiska |
| D13 | Jedna zaakceptowana wersja oferty tworzy jedno zamówienie; zamówienie ręczne bez oferty jest dozwolone | Uzgodnione |
| D14 | Jeden dokument roboczy z jednego zamówienia; może obejmować kilka jego dostaw, jednego klienta, jeden projekt i walutę | Uzgodnione |
| D15 | Ceny netto; najpierw rabat procentowy, potem rabat kwotowy pozycji; bez rabatu nagłówka | Uzgodnione |
| D16 | Ta sama osoba może potwierdzić wykonanie i zatwierdzić rozliczenie, jeśli ma oba osobno nadane uprawnienia | Uzgodnione |

Użyte dalej szczegółowe nazwy stanów, zakres automatyzacji i układ ekranów są proponowanym rozwiązaniem. Zmiany nie mogą naruszać D01–D16 bez nowej decyzji użytkownika. Wcześniejsze oznaczenia P01–P05 dotyczą teraz uzgodnionych reguł, zgodnie z rejestrem na końcu dokumentu.

## 2. Co oznacza konwencja AX2012 w tym projekcie

Zachowujemy listy modułów, kartę nagłówka i siatkę pozycji, grupy/parametry/słowniki, osobne numery biznesowe, akcje dokumentów i dzienniki utrwalonych operacji. Potwierdzenie jest operacją z walidacją i historią; nie sprowadza się do edycji statusu na formularzu.

Wzorzec procesu lead → szansa → oferta → zamówienie występuje w materiałach dotyczących AX2012. Powiązanie projektów ze sprzedażą, zakupami i produkcją również jest zgodne z tym kierunkiem. Źródła odniesienia: [przebieg CRM i sprzedaży AX2012](https://community.dynamics.com/blogs/post/?postid=ccb2f873-b104-47d0-afe7-6218e886bc07), [Microsoft — powiązania modułów z projektami](https://download.microsoft.com/download/4/3/4/4344579B-7D8E-4CDF-A1B0-140E606FBD73/Integration%20points_Project%20management%20and%20accounting%20and%20other%20Microsoft%20Dynamics%20AX%202012%20modules.pdf).

Jest to dostosowanie wzorców AX do zakresu Gr8B. Nie przenosimy automatycznie pełnej księgi głównej, rozrachunków, kosztu magazynowego ani mechanizmu Item requirements. W AX wymagania materiałowe projektu mają własną semantykę przetwarzania; nie są zamiennikiem wszystkich zamówień sprzedaży. [Archiwum dokumentacji Microsoft — Item requirement](https://github.com/MicrosoftDocs/DynamicsAX2012-technet/blob/main/dynamicsax2012-technet/create-an-item-requirement.md).

W interfejsie rozdzielamy:

- **Stan dokumentu** — czy można go edytować i jakie operacje są dostępne.
- **Stan realizacji** — ile zamówiono, wykonano/dostarczono, anulowano i pozostało.
- **Dzienniki dokumentów** — co utrwalono, kiedy, z jakimi danymi i przez kogo.
- **Stan eksportu** — czy utworzono plik, przekazano go i potwierdzono import w Optimie.

Gr8B nie ustawia „Zafakturowano” po samym zatwierdzeniu dokumentu roboczego lub pobraniu pliku. Informacja o rzeczywistej fakturze wymaga potwierdzenia z księgowości.

## 3. Mapa procesu i uczestnicy

```mermaid
flowchart LR
    L[Lead opcjonalny] --> O[Szansa]
    O --> Q[Oferta i wersja wysłana]
    Q --> S[Zamówienie robocze]
    S --> C[Potwierdzenie zamówienia]
    P[Istniejący lub nowy projekt] --> C
    C --> R[Plan realizacji]
    R --> B[Zakupy]
    R --> M[Produkcja]
    R --> W[Zlecenia pracy]
    W --> K[Karty wykonania]
    B --> F[Potwierdzenie dostawy lub wykonania]
    M --> F
    K --> F
    R --> F
    F --> I[Roboczy dokument rozliczeniowy]
    I --> A[Zatwierdzenie do eksportu]
    A --> E[Paczka eksportu do Optimy]
    E --> T[Potwierdzenie importu i referencja zewnętrzna]
```

Strzałki z zakupów, produkcji i kart pracy oznaczają dostarczenie danych do realizacji. Przyjęcie zakupu lub zakończenie produkcji nie potwierdza automatycznie dostawy klientowi. Przejście do F jest osobną operacją uprawnionego użytkownika.

| Rola funkcjonalna | Odpowiedzialność |
|---|---|
| Handlowiec | Klient/kontakt, szansa, oferta, przygotowanie zamówienia |
| Osoba potwierdzająca sprzedaż | Potwierdzenie warunków zamówienia i projektu, zmiany po potwierdzeniu |
| Kierownik projektu | Plan realizacji, zakupy/produkcja/praca, kontrola terminów, akceptacja wykonania |
| Kupiec | Dostawca, zamówienie zakupu, potwierdzenie warunków i odbiór |
| Planista / kierownik produkcji | Zlecenie produkcyjne, operacje, zwolnienie do wykonania, raport wyniku |
| Wykonawca | Rejestracja pracy, ilości i czasu w kartach wykonania |
| Osoba rozliczająca | Przygotowanie dokumentów roboczych z uprawnionych ilości |
| Osoba zatwierdzająca / operator eksportu | Zatwierdzenie dokumentu i eksport, obsługa błędów oraz potwierdzeń |
| Administrator | Użytkownicy, członkostwo spółek, uprawnienia, parametry; nie otrzymuje automatycznie prawa do dowolnej zmiany historii |

To uprawnienia do operacji, nie obowiązek zatrudnienia osobnej osoby dla każdej roli. Jedna osoba może pełnić kilka ról. Obowiązkowe zatwierdzanie przez drugą osobę jest osobną polityką do uzgodnienia, nie domyślną blokadą małej firmy.

## 4. Reguły wspólne

**COM-01 — spółka.** Każdy dokument biznesowy należy do jednej spółki. Widoczny kontekst aktywnej spółki obowiązuje w listach, wyszukiwaniu, operacjach, eksportach i załącznikach. Zmiana kontekstu nie przenosi dokumentu. Członkostwo i uprawnienia są kontrolowane na serwerze.

**COM-02 — numer i klucz.** RecId identyfikuje rekord technicznie; numer służy użytkownikowi. Sekwencje są oddzielne per spółka i typ dokumentu, z opcjonalnym okresem. Raz nadany numer nie jest ponownie wykorzystywany. Numer dokumentu roboczego ERP i numer z Optimy są osobnymi polami.

**COM-03 — źródło dokumentu.** Konwersja zachowuje źródło nagłówka i każdej pozycji. Ponowienie tej samej operacji nie tworzy drugiego dokumentu. Utworzenie kolejnego, odrębnego zamówienia wymaga jawnej operacji, nie ponownego kliknięcia.

**COM-04 — historia.** Zatwierdzenie utrwala dane dokumentu i jego wersję. Późniejsze zmiany klienta, kartoteki lub cennika nie zmieniają utrwalonej wersji. Dokument wykorzystany w dalszym procesie nie jest fizycznie usuwany.

**COM-05 — współbieżność.** Przy zmianie nieaktualnej wersji użytkownik otrzymuje konflikt i możliwość odświeżenia. Sprawdzenie ilości oraz utworzenie dokumentu/rezerwacji rozliczenia odbywają się atomowo.

**COM-06 — klient i projekt.** Potwierdzony dokument sprzedaży ma jednego klienta rozliczeniowego i jeden projekt w nagłówku. W pierwszej wersji nie mieszamy projektów ani klientów na pozycjach jednego dokumentu. Klient projektu i dokumentu musi być zgodny. Projekt nie wiąże dostawcy zakupu z klientem sprzedaży — to odrębne role kontrahentów.

**COM-07 — przejścia stanów.** Statusy mają stabilne kody i etykiety, a nie logikę opartą na przypadkowych RecId słownika. Interfejs udostępnia tylko dozwolone akcje, serwer powtarza kontrolę niezależnie od UI. Powód wymagany dla anulowania, odrzucenia i zamknięcia niewykonanej reszty.

## 5. CRM — klient, lead, szansa i aktywność

### 5.1. Klient i potencjalny klient

Propozycja pierwszej wersji: spółkowa kartoteka partnera handlowego z rozróżnieniem potencjalny klient / klient. Pełny współdzielony Global Address Book AX nie jest wymagany. Zmiana kwalifikacji zachowuje kontakty i historię CRM. Zamówienie może zostać potwierdzone dopiero dla klienta z kompletem uzgodnionych danych rozliczeniowych.

Lead jest opcjonalnym zgłoszeniem wejściowym; nie trzeba tworzyć leada dla stałego klienta. Minimalne stany: Nowy → W kwalifikacji → Zakwalifikowany albo Odrzucony. Kwalifikacja może utworzyć szansę i powiązać/utworzyć partnera, bez automatycznego zakładania projektu. Wykryte podobieństwo nazwy/NIP daje ostrzeżenie i wybór istniejącej kartoteki, zamiast cichego duplikatu.

### 5.2. Szansa sprzedaży

Szansa zawiera temat, klienta/potencjalnego klienta, kontakt, odpowiedzialnego, źródło, przewidywaną datę zamknięcia, walutę, wartość i prawdopodobieństwo. Etap procesu jest oddzielony od wyniku.

| Wymiar | Propozycja wartości | Reguła |
|---|---|---|
| Etap | Kwalifikacja, Analiza potrzeb, Ofertowanie, Negocjacje | Konfigurowalny słownik spółki; wymagana osoba odpowiedzialna |
| Wynik | Otwarta, Wygrana, Przegrana, Anulowana | Wynik końcowy zapisuje datę i autora; przegrana/anulowanie wymagają powodu |

Akcje: Nowa aktywność, Utwórz ofertę, Zmień etap, Oznacz jako przegraną, Anuluj. Rekomendacja: wygrana przy skutecznym potwierdzeniu pierwszego zamówienia pochodzącego z oferty szansy; wartość wygranej wynika z potwierdzonej sprzedaży, a nie z sumy alternatywnych ofert. Kolejne zamówienia mogą rozszerzać sprzedaż tej samej szansy bez wielokrotnego liczenia wyniku w raportach.

Jedna szansa może mieć wiele ofert, w tym alternatywne warianty. Przegrana jednej oferty nie zamyka automatycznie całej szansy. Zamknięcie szansy nie anuluje istniejących potwierdzonych zamówień.

### 5.3. Aktywności i kontakty

Aktywność: typ (telefon/spotkanie/e-mail/zadanie), temat, odpowiedzialny, termin, klient/kontakt, opcjonalna szansa i projekt. Stany: Planowana → W toku → Zakończona albo Anulowana. Zakończenie zapisuje wynik i datę. Dane kontaktu muszą odpowiadać partnerowi; wybór kontaktu obcej firmy jest odrzucany.

Lista ma widoki Moje otwarte, Zaległe, Dzisiaj i Wszystkie dozwolone. Wysłanie e-maila, synchronizacja kalendarza i automatyczne przypomnienia nie są dorozumianym zakresem pierwszej wersji; można zapisać wykonany kontakt ręcznie.

## 6. Oferta handlowa

Oferta zawiera klienta/potencjalnego klienta, kontakt, właściciela, opcjonalną szansę, datę, ważność, walutę, warunki płatności i dostawy, pozycje, notatki oraz załączniki. Projekt jest opcjonalny; jeżeli wskazany, musi być zgodny z klientem i spółką, a zamówienie dziedziczy go przy konwersji.

Pozycja ma kartotekę towaru/usługi, opis handlowy, jednostkę, ilość, cenę netto, rabaty, kod podatku, oczekiwany termin oraz wariant realizacji. Typ pozycja towarowa/usługowa jest oddzielony od sposobu realizacji zakup/produkcja/praca własna — wyrób na zamówienie pozostaje towarem, którego realizacja wymaga produkcji.

| Stan | Dozwolone akcje | Skutek |
|---|---|---|
| Utworzona / Draft | Edytuj, Sprawdź, Wydaj wersję, Anuluj | Dokument edytowalny; kalkulacja serwerowa |
| Wydana / Sent | Nowa wersja, Potwierdź do zamówienia, Oznacz utratę, Anuluj | Zachowana niezmienna wersja przekazana klientowi |
| Potwierdzona / Confirmed | Pokaż zamówienie i wersję źródłową, Kopiuj do nowej oferty | Zakończona konwersja, bez edycji zaakceptowanej treści |
| Utracona / Lost | Pokaż historię, Kopiuj do nowej oferty | Powód przegranej |
| Anulowana / Canceled | Pokaż historię | Wyłączenie dalszej konwersji |

„Wydaj wersję” oznacza wygenerowanie/utrwalenie dokumentu do przekazania. Nie jest dowodem wysłania e-maila; kanał i data przekazania są rejestrowane osobno. Upływ ważności jest widocznym ostrzeżeniem/warunkiem konwersji, nie cichym anulowaniem w tle.

Proponowana kardynalność pierwszej wersji: **jedna zaakceptowana wersja oferty → jedno zamówienie**. Częściowe dostawy są obsługiwane w tym zamówieniu. Zmiana wariantu po wysłaniu tworzy nową wersję z historią; poprzednia pozostaje do wglądu. Konwersja wymaga ważnej wersji albo jawnego przedłużenia ważności, aktywnego klienta oraz poprawnych pozycji i warunków.

Możliwa jest również zaakceptowana w D13 jawna operacja „Nowe zamówienie bez oferty”, np. dla powtarzalnej sprzedaży. Brak oferty nie zwalnia z potwierdzenia warunków i wyboru projektu.

## 7. Zamówienie sprzedaży i projekt

### 7.1. Robocze zamówienie

Powstaje z zaakceptowanej wersji oferty albo ręcznie. Kopiuje dane handlowe i źródłowe pozycje; kolejne zmiany nie przepisują wstecz oferty. Projekt może pozostać pusty do potwierdzenia.

**Akcja Potwierdź**:

1. Sprawdza klienta, spółkę, pozycje, ilości, ceny, podatki, warunki i uprawnienie.
2. Wymaga wyboru istniejącego projektu lub zgody na utworzenie nowego w samym formularzu operacji.
3. Dla nowego projektu nadaje numer i kopiuje klienta, nazwę/opis, walutę raportowania, odpowiedzialnego i planowane daty.
4. Utrwala wersję potwierdzenia zamówienia w dzienniku i jego powiązanie z projektem.
5. Zapisuje całość atomowo. Ponowienie nie tworzy drugiego projektu ani potwierdzenia.

### 7.2. Oddzielne wymiary statusu

| Wymiar | Proponowane wartości | Jak ustalany |
|---|---|---|
| Potwierdzenie | Robocze, Potwierdzone, Zmiana do potwierdzenia, Anulowane | Jawne operacje i wersje potwierdzeń |
| Realizacja | Nierozpoczęta, Częściowa, Wykonana, Anulowana | Z ilości zamówionych, potwierdzonych i anulowanych |
| Dokumentowanie rozliczenia | Brak, Częściowe, Pełne | Ilości objęte zatwierdzonymi dokumentami roboczymi |
| Przekazanie do Optimy | Brak, Częściowe, Pełne, Wymaga wyjaśnienia | Stan konkretnych dokumentów i potwierdzeń importu |

Nagłówek agreguje pozycje. Częściowo wykonane zamówienie nie staje się Wykonane po zatwierdzeniu jednej dostawy. W pełni wykonana ilość z anulowaną resztą jest zamknięta realizacyjnie, ale historia pokazuje anulowaną ilość. Całkowicie anulowane zamówienie nie jest raportowane jako wykonana sprzedaż.

Zmiany po potwierdzeniu wymagają nowej wersji. Nie można obniżyć ilości poniżej już wykonanej, zamienić klienta/projektu pod istniejącymi realizacjami ani dowolnie zmienić ceny ilości już objętych zatwierdzonym rozliczeniem. Dla zmiany ceny pozostałej części rekomendowana jest nowa pozycja lub jawny podział pozycji, z zachowaniem historii.

### 7.3. Karta projektu

Projekt to wspólny kontekst realizacji, nie jeden wielki dokument edytujący wszystkie moduły. Zawiera klienta, kierownika, grupę/typ, daty, walutę raportową, status oraz budżet. Jedna spółka i jeden klient rozliczeniowy na projekt w pierwszej wersji.

Proponowane fazy: Utworzony → W realizacji → Wykonany → Zamknięty. Projekt można Wstrzymać i wznowić z zachowaniem poprzedniej fazy. Anulowanie wymaga braku nieodwracalnych dokumentów lub zamknięcia ich otwartych części. Faza projektu nie zmienia automatycznie statusów dokumentów.

Karta ma zakładki: Przegląd, Sprzedaż, Zakupy, Produkcja, Praca, Realizacja, Rozliczenie, Załączniki i Historia. Dokument można otworzyć lub utworzyć z karty, z przeniesieniem kontekstu projektu. Zamknięcie projektu kontroluje otwarte zamówienia, produkcję/pracę, niewyjaśnione eksporty i nierozliczone ilości. Odstępstwo wymaga uprawnienia i powodu.

### 7.4. Mierniki projektu bez podwójnego liczenia

- Wartość szans/ofert: osobna prognoza, bez dodawania do zamówień.
- Wartość zakontraktowana: potwierdzone zamówienia po odjęciu anulowanej reszty.
- Wartość wykonana: zaakceptowane realizacje wycenione warunkami sprzedaży.
- Wartość przygotowana do rozliczenia: zatwierdzone dokumenty robocze.
- Wartość przekazana/zaimportowana: osobne informacje na podstawie eksportu i potwierdzeń.
- Budżet, zobowiązania zakupowe, przyjęte koszty operacyjne i koszty pracy: osobne miary, z określeniem źródła i daty.

Nie nazywamy sumy dokumentów roboczych przychodem księgowym. Koszty Gr8B są operacyjne, dopóki nie uzgodniono potwierdzonych danych księgowych. Własny półprodukt nie generuje drugi raz kosztu materiałów już ujętych w jego wytworzeniu. Sposób wyceny produkcji i pracy wymaga osobnej specyfikacji; MVP nie obiecuje pełnego rachunku kosztów AX.

## 8. Plan realizacji, zakupy, produkcja i praca

### 8.1. Powiązania i rozdzielenie ilości

Z karty zamówienia/projektu kierownik wybiera pozycje i ilości do zakupienia, wyprodukowania lub wykonania pracą. Powiązanie powstaje na poziomie pozycji/ilości, nie tylko przez luźny numer w opisie. Jedna pozycja sprzedaży może mieć wiele zleceń realizacyjnych.

Propozycja MVP: jeden dokument zakupu, produkcji lub pracy należy do jednego projektu. Zakupy zbiorcze dla wielu projektów i rozliczenia między spółkami są poza MVP. Na tworzeniu zlecenia system pokazuje ilość już zleconą i ostrzega/blokuje nadmierne zlecenie zgodnie z uprawnieniem. Składniki produkcji mogą mieć inne ilości niż wyrób sprzedaży — nie stosujemy prostego limitu 1:1 dla BOM.

### 8.2. Zamówienie zakupu

Nagłówek: dostawca, projekt, kupiec, waluta, warunki, termin i numer. Pozycje: kartoteka/usługa, jednostka, ilość, cena, podatek, źródło zapotrzebowania i termin.

Akcje: Utwórz, Potwierdź, Zmień z nowym potwierdzeniem, Przyjmij częściowo, Anuluj pozostałą ilość. Potwierdzenie i odbiór mają osobne dzienniki. Stany realizacji wynikają z ilości. Przyjęcie usługi wymaga akceptacji wykonania; przyjęcie towaru nie jest potwierdzeniem dostawy do klienta.

Nie wprowadzamy w MVP księgowania faktur zakupu ani pełnych rozrachunków dostawców. Dla kontroli projektu pokazujemy zobowiązanie i koszt operacyjny według jawnej metody, bez sumowania tych samych kwot dwukrotnie.

### 8.3. Zlecenie produkcyjne

Nagłówek: projekt, źródłowa pozycja sprzedaży lub zapotrzebowanie projektu, wyrób, ilość, jednostka, terminy i odpowiedzialny. Operacje i komponenty mogą być skopiowane z prostej BOM/marszruty i stanowią wersję planu zlecenia.

Proponowane stany: Utworzone → Zaplanowane → Zwolnione → Rozpoczęte → Zgłoszone jako zakończone → Zamknięte; Anulowane dla niewykonanej części. Raportowanie ilości dobrej i braków jest oddzielne; zakończenie operacji nie oznacza automatycznie wykonania całego wyrobu. Nadwyżka i braki wymagają jawnej decyzji kierownika.

Zwolnienie daje wykonawcom dostęp do operacji. Zakończenie potwierdza ilość wyprodukowaną, ale do dokumentu rozliczeniowego sprzedaży potrzebne jest jeszcze potwierdzenie dostawy klientowi. Bez zaawansowanego MRP, planowania skończonych zdolności, WIP księgowego i rozliczania odchyleń w MVP.

### 8.4. Zlecenie pracy i karta wykonania

**Zlecenie pracy** określa, co wykonać: projekt, opis, rodzaj pracy, zakres/ilość, termin, odpowiedzialny/zespół, planowany czas i opcjonalne źródło (pozycja sprzedaży albo operacja produkcji). Może być samodzielnym zadaniem projektu. Proponowane stany: Utworzone → Zwolnione → W toku → Wykonane → Zamknięte; dodatkowo Wstrzymane i Anulowane.

**Karta wykonania** rejestruje fakt: jedno zlecenie pracy, wykonawca, data, czas od–do lub czas trwania, ilość dobra, braki, komentarz. Stany: Robocza → Przekazana → Zaakceptowana albo Odrzucona do poprawy. Zaakceptowana karta jest niezmienna; poprawka tworzy ślad odwrócenia/nowego wpisu.

Wiele kart może realizować jedno zlecenie. Nie wolno liczyć tej samej pracy jednocześnie jako dwóch różnych kosztów — karta przypisana do operacji produkcji zasila ją przez zlecenie pracy. Samodzielna praca administracyjna projektu nie zwiększa automatycznie ilości usługi sprzedanej klientowi.

Akceptacja kart może przygotować propozycję wykonania usługi, ale ostateczna akceptacja realizacji sprzedaży jest osobną, jednoznaczną operacją. Tryb z prostym wpisaniem liczby godzin wystarcza w MVP; rejestrator start/stop i kontrola nakładających się przedziałów wymagają doprecyzowania.

### 8.5. Granica uproszczonego magazynu

MVP prowadzi kartoteki, jednostki i rejestr ilości przyjętych/wykonanych/dostarczonych dla dokumentów. Potwierdzenie dostawy zawiera co najmniej datę, odbiorcę, adres, pozycje i ilości. Usługa ma akceptację wykonania zamiast ruchu magazynowego.

Bez WMS, partii, numerów seryjnych, automatycznych rezerwacji i wyceny zapasu. Raport dostępności z takiego uproszczonego rejestru nie jest obietnicą pełnego stanu magazynowego. Potwierdzenie dostawy jest dokumentem operacyjnym, bez dorozumianego księgowania magazynu.

## 9. Dostawa / wykonanie i ilości do rozliczenia

Każda pozycja potwierdzenia dostawy lub wykonania wskazuje pozycję zamówienia, projekt, datę, jednostkę i ilość. Częściowa realizacja tworzy kolejny wpis dziennika; nie nadpisuje wcześniejszej wartości.

Proponowane wielkości dla pozycji sprzedaży:

```text
QOrdered       — ilość zamówiona w obowiązującej wersji
QCanceled      — anulowana niewykonana ilość
QAccepted      — suma zaakceptowanych dostaw/wykonań minus ważne odwrócenia
QDocumented    — ilość objęta nieanulowanymi dokumentami zatwierdzonymi do eksportu
QRemaining     = QOrdered - QCanceled - QAccepted
QAvailable     = QAccepted - QDocumented

0 <= QAccepted <= QOrdered - QCanceled
0 <= QDocumented <= QAccepted
```

W MVP ilości nieujemne, bez automatycznej tolerancji nadrealizacji. Dokument roboczy wskazuje konkretne realizacje, które rozlicza. Jeżeli obejmuje wiele dostaw, zachowuje przydział ilości do każdej z nich. Walidacja i rezerwacja QDocumented następują przy zatwierdzeniu, nie przy samym utworzeniu szkicu. Równoległe szkice mogą wskazywać tę samą ilość, ale tylko pierwszy poprawnie zatwierdzony dokument ją zajmie; drugi otrzyma czytelny konflikt.

Odwrócenie realizacji jest dopuszczalne tylko, jeśli nie spowoduje QAccepted<QDocumented. Gdy już przygotowano rozliczenie, najpierw trzeba wyjaśnić/anulować je zgodnie ze stanem eksportu. Zwrot towaru i formalna korekta faktury w Optimie są osobnym procesem, poza zwykłym anulowaniem pozostałej ilości zamówienia.

Przykład: zamówiono 10 szt., zaakceptowano dostawę 4 szt. Można zatwierdzić dokumenty na 2+2 szt. albo jeden na 4 szt.; nie można na 5 szt. Po kolejnej dostawie 6 szt. dostępne jest dalsze 6 szt. Akceptacja karty pracy lub zakończenie produkcji nie omija tej kontroli.

## 10. Ceny, rabaty, podatki i waluty — proponowany kontrakt

Pierwsza wersja liczy ceny netto. Rabat procentowy i kwotowy mają jednoznaczną kolejność: najpierw procent, potem rabat kwotowy całej pozycji. Podatek ma kod oraz stawkę procentową, np. 23, a w obliczeniu stosowane jest /100. Kody zwolnienia lub niepodlegania nie są utożsamiane automatycznie ze zwykłą stawką 0%.

```text
Baza           = Ilość × CenaJednostkowaNetto
PoRabacieProc  = Baza × (1 - RabatProcent / 100)
NettoPozycji   = PoRabacieProc - RabatKwotowyPozycji
VATPozycji     = NettoPozycji × StawkaProcent / 100
BruttoPozycji  = NettoPozycji + VATPozycji
```

Walidacja: ilość>0, cena>=0, rabat 0–100%, rabat kwotowy nie większy od wartości po rabacie procentowym. Zerowa cena wymaga jawnej akcji/uprawnienia; nie jest zamiennikiem brakującej ceny. Sumy wylicza serwer, wartości przesłane z przeglądarki nie są źródłem prawdy.

Propozycja: ceny i ilości do 6 miejsc po przecinku; kwoty do precyzji waluty, dla PLN 2 miejsca. Kalkulacja pozycji, podsumowania VAT i eksport muszą mieć jeden zatwierdzony profil zaokrągleń zgodny z odbiorcą Optima. Nie ustalamy niezależnie innego algorytmu w każdym module. Profil oraz reguły podziału reszty wymagają przykładów akceptacyjnych przed implementacją.

Rabat kwotowy całej pozycji jest dzielony na częściowe rozliczenia proporcjonalnie; ostatnia część przejmuje resztę zaokrągleń. Wartości zatwierdzonych dokumentów nie są później przeliczane po zmianie ceny zamówienia. Rabat nagłówka i wielopoziomowe umowy cenowe są poza propozycją MVP.

Dokument ma jedną walutę; realizacje i rozliczenia dziedziczą walutę zamówienia. Kurs, data kursu i źródło są jawne przy przeliczaniu na walutę raportową projektu. Nie sumujemy PLN i EUR bez przeliczenia. Obsługiwane waluty, źródło kursów i zasady podatkowe należy potwierdzić z księgowością — ten dokument nie rozstrzyga obowiązków prawnych.

Przykład kontrolny PLN, bez rabatu kwotowego: 10 szt. × 100,00, rabat 10%, VAT 23% → netto 900,00, VAT 207,00, brutto 1 107,00. Część 4 szt. → 360,00 + 82,80 = 442,80. Część 6 szt. → 540,00 + 124,20 = 664,20. Suma części odpowiada całości.

## 11. Dokument roboczy do księgowości

W UI zalecana nazwa: **Dokument roboczy sprzedaży** lub **Propozycja rozliczenia**. Wydruk oznaczony jako dokument roboczy; nie sugeruje faktury wystawionej w Gr8B.

Propozycja MVP: jeden dokument obejmuje jedno zamówienie, jednego klienta, jedną spółkę, jeden projekt i jedną walutę. Wiele zaakceptowanych dostaw jednego zamówienia można połączyć. Dokumenty zbiorcze z wielu zamówień, zaliczki oraz formalne faktury korygujące pozostają poza MVP.

| Stan dokumentu | Edycja | Operacje |
|---|---|---|
| Roboczy / Draft | Dane i wybrane ilości dozwolone; źródłowe ceny według warunków zamówienia | Sprawdź, Zatwierdź do eksportu, Usuń szkic |
| Zatwierdzony / ApprovedForExport | Treść i snapshot zablokowane; ilości zajęte w rozliczeniu | Utwórz eksport, Anuluj pod warunkiem braku możliwego importu |
| Anulowany / Canceled | Brak edycji, zachowana historia i numer | Pokaż powód oraz dokument zastępujący |

Zatwierdzenie sprawdza aktualny QAvailable, aktualną wersję danych, komplet danych klienta i spółki, mapowanie do eksportu oraz sumy. Snapshot obejmuje sprzedawcę, nabywcę, adresy, identyfikatory, płatności, opisy, jednostki, ceny, rabaty, podatki, walutę i kurs. Zmiana kartoteki po zatwierdzeniu nie zmienia eksportowanej treści.

Szkic nie ma prawa swobodnie zmienić ceny względem potwierdzonych warunków; odstępstwo prowadzi do zmiany warunków w kontrolowanej operacji sprzedaży. Samo odrzucenie pliku przez Optimę nie zwalnia zajętych ilości — dokument można poprawić przez kontrolowane zastąpienie lub ponowić po usunięciu błędu konfiguracji.

Jeśli plik został już udostępniony operatorowi, Gr8B nie może zakładać, że nie został zaimportowany. Anulowanie wymaga wtedy udokumentowanego potwierdzenia braku importu albo procedury uzgodnienia z księgowością. Przy potwierdzonym imporcie nie zwalniamy ilości przez lokalne usunięcie dokumentu. Reguły korekty i zastąpienia muszą zachować odnośnik do dokumentu zewnętrznego.

## 12. Eksport do Comarch ERP Optima

### 12.1. Uzgodniona odpowiedzialność i kandydat integracji

Gr8B przygotowuje i zatwierdza dane robocze. Optima jest pierwszym systemem odbiorczym; finalne wystawienie i dalsza obsługa księgowa odbywają się poza Gr8B. Dokładne miejsce importu musi potwierdzić operator księgowości.

Comarch dokumentuje import dokumentów handlowych XML, w tym faktur sprzedaży. Pełny opis struktury wskazuje jako dostępny autoryzowanym partnerom. Jest to **kandydat do próby integracyjnej**, nie potwierdzony kontrakt Gr8B. Nie obiecujemy, że dowolny własny XML będzie przyjęty ani że wybrany import zawsze tworzy dokument w buforze. [Comarch — import/eksport XML](https://pomoc.comarch.pl/optima/pl/2027/dokumentacja/eksport-i-import-dokumentow-przez-pliki-xml/).

Praca rozproszona jest innym mechanizmem wymiany danych sprzedaży i księgowości; nie należy utożsamiać jej z dowolnym importem dokumentu roboczego. [Comarch — praca rozproszona](https://pomoc.comarch.pl/optima/pl/2026/dokumentacja/praca-rozproszona/).

### 12.2. Proponowany przebieg pierwszej integracji

1. Dla spółki skonfigurować identyfikator docelowej firmy/bazy w Optimie oraz wersję profilu eksportu.
2. Wykonać walidację kartotek: kontrahent, towary/usługi, jednostki, podatki, płatności i waluta. Mapowania zewnętrzne należą do spółki; kod/nazwa nie są automatycznie globalnym kluczem.
3. Utworzyć paczkę z zatwierdzonych dokumentów tej samej spółki. Manifest zapisuje identyfikator paczki, dokumenty, wersje, autora, czas, profil i sumy kontrolne.
4. Wygenerować plik/pliki zgodne z potwierdzonym kontraktem. Zapis paczki i listy dokumentów jest trwały przed umożliwieniem pobrania pliku.
5. Uprawniony operator importuje plik w środowisku Optimy. Brak bezpośredniego zapisu do bazy Optimy.
6. Zapisać wynik per dokument: zaimportowany/odrzucony/nieznany, zewnętrzny identyfikator i numer, data oraz dowód potwierdzenia. W MVP potwierdzenie może być ręczne i audytowane; automatyczny zwrot wymaga osobnego kontraktu.
7. Jeśli Optima nadaje finalny numer dopiero później, oddzielić potwierdzenie importu roboczego od referencji do wystawionej faktury. Nie utożsamiać importu z zaksięgowaniem.

| Stan eksportu | Znaczenie |
|---|---|
| Nieeksportowany | Brak wygenerowanej paczki |
| Przygotowany | Plik gotowy, utrwalone powiązanie dokumentu i paczki |
| Udostępniony | Plik pobrany/przekazany; import możliwy, wynik jeszcze nieznany |
| Import potwierdzony | Operator lub integracja potwierdzili odbiór konkretnego dokumentu |
| Odrzucony | Znana odmowa importu i przyczyna |
| Wymaga wyjaśnienia | Nie wiadomo, czy operacja po stronie Optimy się powiodła |

Stan paczki jest agregatem stanów dokumentów — częściowy import nie oznacza przyjęcia całej paczki. Ponowienie eksportu udostępnia te same dane i identyfikatory; nie tworzy nowego dokumentu sprzedaży. Ochrona przed ponownym importem w Optimie wymaga sprawdzenia jej możliwości i procedury operatora. Sama idempotencja w Gr8B nie zapewnia jej w systemie odbiorczym.

### 12.3. Warunki odbioru integracji i zależności

Przed implementacją adaptera trzeba potwierdzić: wersję i moduły Optimy, miejsce importu, wymagany format/specyfikację lub zatwierdzone pliki referencyjne, zasady numeracji, bufor/ostateczny dokument, mapowania VAT i jednostek, zaokrąglenia oraz wykrywanie duplikatów. Nie wymaga to instalacji Optimy na VPS ani na MacBooku; próba importu odbywa się w środowisku operatora Optimy.

Odbiór wymaga rzeczywistego importu testowego w oddzielnej firmie/bazie Optimy: klient, dwie pozycje, rabaty, częściowa realizacja, sumy, ponowienie, błąd mapowania i rozdzielenie dwóch spółek. Wygenerowanie poprawnego składniowo XML nie wystarcza. Obsługa KSeF nie powstaje w Gr8B ani jako część adaptera.

## 13. Proponowane ekrany i akcje

| Moduł | Lista / karta | Główne akcje |
|---|---|---|
| CRM | Klienci, potencjalni klienci, kontakty, szanse, aktywności; leady opcjonalnie | Kwalifikuj, Nowa szansa, Nowa aktywność, Utwórz ofertę |
| Sprzedaż | Wszystkie oferty; karta nagłówka/pozycji i wersje | Wydaj wersję, Potwierdź do zamówienia, Utracona, Anuluj |
| Sprzedaż | Wszystkie zamówienia, Do realizacji, Do rozliczenia | Potwierdź, Nowe potwierdzenie, Utwórz zakup/produkcję/pracę, Potwierdź realizację |
| Projekty | Wszystkie projekty, Moje aktywne, Zagrożone terminy | Dokumenty powiązane, Plan realizacji, Zmień fazę, Zamknij |
| Zakupy | Zamówienia i oczekiwane przyjęcia | Potwierdź, Przyjmij, Anuluj resztę |
| Produkcja | Zlecenia i operacje | Zaplanuj, Zwolnij, Rozpocznij, Zgłoś zakończenie, Zamknij |
| Praca | Moje zadania, Zlecenia pracy, Karty do akceptacji | Przekaż kartę, Zaakceptuj, Odrzuć, Zakończ zadanie |
| Rozliczenie | Dokumenty robocze, Do eksportu, Wymagające wyjaśnienia | Zatwierdź, Eksportuj do Optimy, Potwierdź import, Zapisz błąd |
| Administracja | Spółki, użytkownicy, uprawnienia, numeracje, słowniki i parametry | Zmiana aktywnej spółki, członkostwo, konfiguracja eksportu |

Na kartach: panel akcji, sekcje nagłówka, siatka pozycji, podsumowania, dokument źródłowy i dzienniki. Zatwierdzonych danych nie edytujemy przez ogólny formularz CRUD. Etykiety i komunikaty są biznesowe; wyjątki EF i szczegóły kontenera nie trafiają do zwykłego użytkownika.

Nazewnictwo robocze do dalszego projektu danych: SalesQuotationTable/Line dla ofert, SalesTable/Line dla zamówień, PurchTable/Line dla zakupów, ProjTable dla projektu i ProdTable dla produkcji. Potwierdzenia i realizacje mają dzienniki nagłówek/pozycje (Jour/Trans). Nowe pojęcia Gr8B, takie jak zlecenie pracy i propozycja eksportu, otrzymają jawne nazwy odróżniające je od faktury zaksięgowanej. Nie używamy nazwy CustInvoiceJour dla zwykłego szkicu, aby nie sugerować księgowania. To propozycja słownika w stylu AX, nie gotowy schemat ani polecenie zmiany istniejących nazw.

### Przykład wspólnej realizacji

Klient zamawia w pierwszym zamówieniu 10 wyrobów na zamówienie oraz usługę montażu. Przy potwierdzeniu powstaje projekt. Kolejne zamówienie tego klienta może zostać podłączone do tego samego projektu. Kierownik tworzy zakup materiałów, zlecenie produkcyjne i samodzielne zlecenie montażu; wykonawcy rejestrują karty pracy.

Zakończenie produkcji 4 wyrobów nie uruchamia rozliczenia sprzedaży. Dopiero potwierdzenie dostawy tych 4 sztuk udostępnia je do dokumentu roboczego. Usługa montażu ma własne potwierdzenie wykonania — nie jest automatycznie wykonana po samej dostawie wyrobów. Kolejna dostawa obejmuje pozostałe 6 sztuk. Projekt pokazuje osobno oba zamówienia, zlecenia realizacyjne, dostawy, karty pracy i dokumenty rozliczeniowe, bez dodawania wartości tych samych zdarzeń do jednej sumy sprzedaży.

## 14. Scenariusze akceptacyjne do przyszłych story

| ID | Scenariusz | Oczekiwany wynik |
|---|---|---|
| AC01 | Szansa i oferta bez projektu | Dozwolone; brak przypadkowego projektu po samym zapisaniu oferty |
| AC02 | Potwierdzenie zamówienia bez wskazanego projektu | Operacja wymaga utworzenia/wyboru projektu; zapis potwierdzenia nie może pozostać bez projektu |
| AC03 | Dwa potwierdzenia tego samego żądania tworzącego projekt | Jeden projekt i jeden wynik operacji |
| AC04 | Drugie zamówienie dla tego samego klienta i projektu | Dozwolone w tej samej spółce; historia źródeł odrębna |
| AC05 | Projekt innego klienta lub spółki | Odrzucone także po ręcznej zmianie żądania |
| AC06 | Nowa wersja wysłanej oferty | Poprzednia wersja i jej treść pozostają dostępne; konwersja wskazuje konkretną wersję |
| AC07 | Zamówiono 10, zaakceptowano 4, próba dokumentu na 5 | Zatwierdzenie odrzucone; dostępne 4 |
| AC08 | Dwa szkice po 4 na dostępne 4, równoległe zatwierdzenie | Jeden sukces, drugi kontrolowany konflikt; brak podwójnego rozliczenia |
| AC09 | Zakup przyjęty lub produkcja zakończona bez dostawy klientowi | Nie zwiększa ilości dostępnej do dokumentu sprzedaży |
| AC10 | Dwie zaakceptowane karty tego samego zlecenia pracy | Czas i wykonanie sumują się raz; realizacja sprzedaży wymaga właściwej akceptacji |
| AC11 | Rozliczenie 4+6 szt. z przykładu kalkulacji | Suma netto/VAT/brutto zgodna z całością i profilem Optimy |
| AC12 | Zmiana adresu klienta po zatwierdzeniu dokumentu | Snapshot zatwierdzonego dokumentu pozostaje niezmieniony |
| AC13 | Pobranie pliku eksportu | Stan udostępnienia, bez automatycznego potwierdzenia importu lub faktury |
| AC14 | Ponowienie po nieznanym wyniku importu | Ten sam dokument i identyfikator; bez cichego wygenerowania nowego dokumentu |
| AC15 | Część dokumentów paczki przyjęta, część odrzucona | Stany per dokument, bez oznaczenia całości jako zaimportowanej |
| AC16 | Dwie spółki z własnym klientem i numeracją | Brak przenikania list, lookupów, cache, powiązań i plików eksportu |
| AC17 | Anulowanie dokumentu po udostępnieniu pliku | Wymaga wyjaśnienia losu importu; brak automatycznego zwolnienia ilości |

## 15. Granice pierwszego zakresu i decyzje do przeglądu

Główny zakres obejmuje CRM/sprzedaż, projekt, minimalną realizację zakupem/produkcją/pracą, częściowe potwierdzenia i dokumenty robocze z eksportem do Optimy. To zakres produktu do rozpisania na etapy — nie wymóg dostarczenia wszystkich modułów w jednym PR lub wydaniu.

Rekomendowana kolejność funkcjonalna: fundament spółek/kartotek → szansa/oferta/zamówienie/projekt → ręczne potwierdzenie dostawy/wykonania → dokument roboczy → próba i adapter eksportu Optima → rozbudowa zakupów, produkcji i pracy. Walidację kontraktu Optimy rozpocząć wcześnie, przed zamknięciem kalkulacji i schematu dokumentów.

Poza pierwszą wersją: zaliczki, dokumenty przed wykonaniem, wieloprojektowe dokumenty zbiorcze, intercompany, księga główna, rozrachunki i bank, zaawansowany magazyn/MRP, rozbudowany silnik workflow, formalne korekty i zwroty obsługiwane w pełni w Gr8B. KSeF pozostaje poza całym projektem.

Do przeglądu przed zamknięciem etapu 2:

| ID | Propozycja / decyzja | Znaczenie |
|---|---|---|
| P01 | Zaakceptowane: jedna wersja oferty → jedno zamówienie, realizacja częściami | Zamknięte, D13 |
| P02 | Zaakceptowane: zamówienie ręczne bez oferty dozwolone | Zamknięte, D13 |
| P03 | Zaakceptowane: jeden dokument roboczy z jednego zamówienia, z wieloma dostawami | Zamknięte, D14 |
| P04 | Zaakceptowane: ceny netto, rabat procentowy przed kwotowym pozycji, brak rabatu nagłówka | Zamknięte, D15; profil zaokrągleń pozostaje P06 |
| P05 | Zaakceptowane: jedna osoba może wykonać oba kroki przy osobno nadanych prawach | Zamknięte, D16; konkretne przypisania użytkowników konfiguruje administrator |
| P06 | Waluty produkcyjne, źródło kursu i profil zaokrągleń | Zgodność raportów i importu Optima |
| P07 | Wersja/moduły Optimy, format i miejsce importu, numeracja oraz informacja zwrotna | Blokada implementacji adaptera, bez blokowania CRM |
| P08 | Model kosztu operacyjnego projektu i dokładność rejestracji pracy | Granica raportowania kosztów |
| P09 | Czy leady, wydruk oferty i załączniki muszą wejść do pierwszego wydania | Priorytety wydania, nie zmiana głównego procesu |

P06–P09 pozostają jawne i nie są uznane za zatwierdzone przez akceptację pakietu P01–P05. Backlog nadaje im właściciela, zależności i warunek odbioru. Claude Code nie powinien sam ustalać formatu Optimy ani reguł księgowych na podstawie starego kodu.
