# Gr8B — mapa dostarczania produktu

Mapa zakresu i kolejności, nie ręczna kopia statusów. Aktualny postęp: [GitHub Projects](https://github.com/users/webistapl/projects/1), [Issues](https://github.com/webistapl/GR8B/issues). Kontrakty funkcjonalne: [procesy i decyzje](Gr8B/docs/analiza/04-procesy-docelowe-AX2012.md), [operacje](Gr8B/docs/analiza/05-specyfikacja-operacji-sprzedazy-i-projektu.md).

## Etapy

| Etap | Rezultat | Warunek odbioru |
|---|---|---|
| R0 — fundament | Bezpieczna administracja, wspierana platforma, pusta baza Code First, spółki, integralność, numeracja i rozpoznanie kontraktu Optimy | Izolowane testy bezpieczeństwa/PostgreSQL oraz rzeczywisty wynik próby Optimy albo jawna blokada jej zadania |
| R1 — sprzedaż | Kartoteki, szansa, wersja oferty, zamówienie ręczne lub z oferty, projekt od potwierdzenia | Jednoznaczna konwersja, spójne warunki, historia i wiele zamówień projektu |
| R2 — realizacja i rozliczenie | Częściowe dostawy/wykonania, dokument roboczy, paczka eksportu i wynik importu Optimy | Brak podwójnego rozliczenia, poprawne snapshoty, ponowienia i potwierdzony import |
| R3 — realizacja projektu | Zakupy, prosta produkcja, samodzielne zlecenia pracy i karty wykonania | Spójne źródła i ilości; zakup/produkcja/praca nie stają się automatycznie dostawą klientowi |
| R4 — eksploatacja | Staging i Docker na OVH, kontrolowane wdrożenie, obserwowalność, backup poza VPS i restore | Dowody wdrożenia/odtworzenia oraz uzgodnione RPO/RTO |

Etapy nie są datami ani estymatami. Zależności konkretnych zgłoszeń mają pierwszeństwo przed prostą kolejnością numerów story. Rozpoznanie Optimy zaczyna się wcześnie; nie wymaga ukończenia całej sprzedaży.

## Epiki GitHub

| Epic | Zakres |
|---|---|
| [EP-01](https://github.com/webistapl/GR8B/issues/1) | Bezpieczeństwo, platforma, Code First i spółki |
| [EP-02](https://github.com/webistapl/GR8B/issues/2) | CRM i ofertowanie |
| [EP-03](https://github.com/webistapl/GR8B/issues/3) | Zamówienia, projekty i realizacja częściowa |
| [EP-04](https://github.com/webistapl/GR8B/issues/4) | Dokumenty robocze i eksport do Optimy |
| [EP-05](https://github.com/webistapl/GR8B/issues/5) | Zakupy, produkcja i praca |
| [EP-06](https://github.com/webistapl/GR8B/issues/6) | Środowiska, CI i OVH |

Pełne mapowanie Feature → User Story → Task: [indeks GitHub](Gr8B/docs/backlog/GITHUB.md). Kryteria i baza zakresu: [backlog](Gr8B/docs/backlog/README.md).

## Uzgodnienia wymagające osobnych prac

- P06: silnik kalkulacji US-011 jest niezależny od Optimy; zatwierdzenie produkcyjnego profilu US-032/TSK-021 zależy od US-019. Wydanie wersji oferty i potwierdzenie zamówienia wymagają zatwierdzonego profilu.
- P07: wersja/moduły, format, miejsce importu i wynik Optimy — US-019, następnie US-020/US-021.
- P08: koszt operacyjny i rejestracja pracy — odpowiednie story zakupów, produkcji i pracy.
- P09: zakres leadów, wydruku i załączników pierwszego wydania — decyzja przy odpowiednich story CRM/ofert.

Poza pierwszym zakresem: transfer historycznych danych MSSQL, zaliczki, pełna księgowość, WMS/MRP i zbiorcze rozliczenia wielu zamówień. KSeF pozostaje poza całym projektem.

Rozstrzygnięcia przeglądu Claude: [rejestr](Gr8B/docs/analiza/06-rozstrzygniecia-przegladu-Claude.md). Minimalne CI US-033 powstaje przed migracją; staging US-034 nie czeka na Optimę. US-035 obejmuje prawa operacji, US-036 porządki zasobów UI. US-030 jest bramką produkcyjną po backup/restore US-031.
