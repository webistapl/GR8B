# Proces szansy sprzedaży (TSK-017 / US-009)

Stan na 2026-12-16. Zakres: jedna kanoniczna szansa (`CrmOpportunityTable`) bez obowiązku projektu, z etapem oddzielonym od wyniku. Aktywności i filtry aktywności to TSK-018; oferty, zamówienia i wygrana to osobne zadania.

## Co zastępuje poprzednie modele

| Wcześniej | Teraz |
|---|---|
| `SalesOpportunity` (równoległy model tekstowy, już wyłączony z modelu EF) | pozostaje wyłączony; brak ekranów i zapisów |
| `CrmOpportunityTable` z `StatusId` (słownik po RecId) | wynik to stabilny kod `Outcome`; tabela `CrmOpportunityStatusTable` i kolumna `StatusId` usunięte |
| szansa bez spółki, z opcjonalnym klientem i odpowiedzialnym | `DataAreaId`, wymagani klient, etap i odpowiedzialny, token wersji (`xmin`) |

## Reguły

- **Etap** (`StageId`, słownik spółki `CrmOpportunityStageTable`) i **wynik** (`Outcome`: `Open`, `Won`, `Lost`, `Cancelled`) to osobne pola. Zmiana etapu możliwa tylko dla otwartej szansy; każda zmiana (także etap początkowy) dopisuje wiersz do `CrmOpportunityStageHistory` w tej samej transakcji co zmianę szansy.
- **Zamknięcie** ręcznie: przegrana lub anulowanie; wymagany niepusty powód (do 500 znaków) i data (nie z przyszłości); zapisywany jest też autor (`ClosedBy`). Wygrana nie jest ustawiana ręcznie: wynika z potwierdzenia zamówienia z oferty szansy (osobne zadania). Zamknięta szansa jest tylko do odczytu. Brak ponownego otwarcia (nie ma takiej decyzji w specyfikacji).
- **Klient i kontakt**: klient z tej samej spółki (złożony FK); kontakt musi należeć do TEGO klienta i spółki (złożony FK `DataAreaId, CustId, ContactPersonRecId` do alternatywnego klucza kontaktu). Obce referencje odrzuca serwis i baza.
- **Kwota** netto ≥ 0, dwa miejsca po przecinku, wymaga waluty; prawdopodobieństwo 0-100. Profil walut i zaokrągleń (P06) pozostaje do rozstrzygnięcia: szansa przechowuje tylko wskazaną walutę, bez przeliczeń.
- **Zapis**: spółka, autor, wynik i znaczniki ustawia serwer; formularz (`OpportunityFormVM`) ich nie zawiera. Współbieżność: token wersji, stara strona daje komunikat o konflikcie bez nadpisania. Błąd wiązania modelu zatrzymuje zapis.
- Jedna przegrana oferta lub szansa nie zamyka pozostałych szans klienta (brak automatyki między szansami).

## Ekrany

`/CrmOpportunityTables`: lista z widokami Otwarte (domyślny), Moje otwarte, Zamknięte, Wszystkie; karta z historią etapów, zmianą etapu i akcją Zamknij; formularz tworzenia/edycji (lista kontaktów zawęża się do wybranego klienta). Wszystko w zakresie bieżącej spółki (`[RequireCompany]`). Pozycji menu nie dodano (menu pochodzi z bazy; do uzgodnienia).

## Otwarte decyzje i ograniczenia

- Słownik etapów jest słownikiem spółki (decyzja właściciela z 18 grudnia 2026, zgodna ze specyfikacją 5.2): każdy etap ma `DataAreaId`, nazwa jest unikalna w spółce, a szansa i historia etapów wskazują etap własnej spółki przez złożone FK. Etap innej spółki serwis odrzuca jak nieistniejący. Migracja `OpportunityStagesPerCompany` kopiuje dotychczasowe etapy globalne do każdej spółki i odmawia, gdy istnieją już szanse lub historia. Ekranu administracji słownika nadal nie ma; `tools/dev-seed-companies.sql` zakłada demonstracyjne etapy z propozycji procesu w DEV1 i DEV2 (nie są daną produkcyjną). Nowa baza bez etapów pokazuje ostrzeżenie zamiast domyślnego RecId.
- Migracja `OpportunityProcess` odmawia, gdy tabela szans zawiera wiersze (brak spółki do przypisania); w repozytorium nigdy nie było do niej UI ani danych.
- Leady (`LeadId`) pozostają kolumną bez ekranu (zależą od P09). Wygrana, powiązanie z ofertami i raport wartości: osobne zadania.
- Odpowiedzialny to dowolny pracownik; powiązanie konto-pracownik i ograniczenie do członków spółki wynikają z US-005/US-035.
