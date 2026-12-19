# Kontrakt importu Comarch ERP Optima: arkusz ustaleń i scenariusz próby

Wersja kontraktu: **0.1 (szkic do uzupełnienia przez właściciela Optimy)**, 16 grudnia 2026. Zadanie: [TSK-037 #88](https://github.com/webistapl/GR8B/issues/88), rodzic [US-019 #39](https://github.com/webistapl/GR8B/issues/39). Reguły: D11, P06, P07 w [procesach docelowych](../analiza/04-procesy-docelowe-AX2012.md) (p. 12) i [specyfikacji operacji](../analiza/05-specyfikacja-operacji-sprzedazy-i-projektu.md) (OP-07, OP-08).

**Status: kontrakt nie jest potwierdzony.** Dokument zbiera pytania, wymagane dowody i jawne braki. Nie definiuje własnego formatu XML, mapowania podatków ani zasad księgowych. Kolumny „Potwierdzenie” uzupełnia właściciel Optimy lub operator księgowości; do tego czasu adapter eksportu (TSK-039) nie powinien być implementowany ponad strukturę paczki i manifest.

## 1. Co jest ustalone

| Ustalenie | Źródło |
|---|---|
| Optima jest pierwszym systemem odbiorczym. | D11 |
| Gr8B przygotowuje dokumenty robocze i plik; **nie zapisuje do bazy Optimy** i nie wystawia faktury. Pobranie pliku nie oznacza importu. KSeF jest poza projektem. | proces p. 12.2, AGENTS.md |
| Comarch dokumentuje import dokumentów handlowych XML, ale pełny opis struktury jest dostępny autoryzowanym partnerom. To kandydat do próby, nie kontrakt. | proces p. 12.1 |
| Praca rozproszona jest innym mechanizmem i nie jest utożsamiana z importem dokumentu roboczego. | proces p. 12.1 |
| Potwierdzenie importu w MVP może być ręczne i audytowane; automatyczny zwrot wymaga osobnego kontraktu. | proces p. 12.2 pkt 6 |
| Import roboczy nie jest zaksięgowaniem; ewentualny numer wystawionej faktury to osobna referencja. | proces p. 12.2 pkt 7 |

## 2. Arkusz ustaleń (do wypełnienia)

Każdy wiersz wymaga: wartości, źródła (dokument/numer wersji/osoba), daty i osoby potwierdzającej. Puste pole = **brak**, nie wartość domyślna.

| Nr | Pytanie | Wartość | Źródło i dowód | Potwierdził / data | Status |
|---|---|---|---|---|---|
| 1 | Wersja Optimy (wydanie, numer kompilacji) oraz środowisko testowe | | | | Brak |
| 2 | Moduły licencjonowane i używane (Handel, Faktury, Księga Handlowa, inne) | | | | Brak |
| 3 | Rodzaj dokumentu importowanego: faktura sprzedaży, zamówienie, dokument roboczy/bufor, inny | | | | Brak |
| 4 | Miejsce importu w interfejsie Optimy i wymagane uprawnienia operatora | | | | Brak |
| 5 | Legalne źródło specyfikacji formatu (dokument partnerski, licencja, numer wersji) | | | | Brak |
| 6 | Dopuszczalny format pliku: XML, wersja schematu, kodowanie, ograniczenia rozmiaru, wiele dokumentów w pliku | | | | Brak |
| 7 | Czy import tworzy dokument w buforze czy zatwierdzony; czy da się wymusić bufor | | | | Brak |
| 8 | Korelacja dokumentu: pole przenoszące identyfikator Gr8B (np. numer zewnętrzny/uwagi), jego długość i unikalność; zachowanie przy ponownym imporcie tego samego identyfikatora | | | | Brak |
| 9 | Sposób potwierdzenia wyniku per dokument (raport importu, numer nadany w Optimie, ręczne potwierdzenie), moment nadania numeru finalnego | | | | Brak |
| 10 | Zakres: jedna firma/baza Optimy na spółkę Gr8B? identyfikator firmy docelowej | | | | Brak |
| 11 | Kontrahent: klucz dopasowania (NIP, kod, nazwa), zachowanie przy braku w Optimie, dane wymagane | | | | Brak |
| 12 | Towary i usługi: klucz (kod/nazwa), wymagane kartoteki, jednostki miary i ich kody | | | | Brak |
| 13 | Podatki: stawki, kody grup VAT, zasady dla pozycji zwolnionych i NP; brak wartości domyślnej | | | | Brak |
| 14 | Waluta, źródło kursu i data kursu; dokument w walucie obcej (**P06**) | | | | Brak |
| 15 | Profil zaokrągleń: poziom (pozycja/podsumowanie VAT), algorytm, reszta (**P06**, [#116](https://github.com/webistapl/GR8B/issues/116)) | | | | Brak |
| 16 | Rabaty: przekazywanie rabatu procentowego i kwotowego pozycji (zgodnie z D15), brak rabatu nagłówka | | | | Brak |
| 17 | Płatność: forma, termin, rachunek | | | | Brak |
| 18 | Numeracja: kto nadaje numer (Optima czy Gr8B), seria dokumentu | | | | Brak |
| 19 | Odrzucenia: format komunikatu o błędzie, import częściowy (czy wiele dokumentów w pliku może się powieść częściowo) | | | | Brak |
| 20 | Ponowienie tego samego pliku: czy tworzy duplikat, czy jest odrzucone | | | | Brak |
| 21 | Dane osobowe i ochrona pliku: retencja, kto pobiera, nośnik przekazania | | | | Brak |
| 22 | Wsparcie producenta w razie niejasności (kontakt techniczny, umowa partnerska) | | | | Brak |

## 3. Jawne braki blokujące implementację

- Brak potwierdzonej wersji i modułów (wiersze 1–2).
- Brak legalnej specyfikacji formatu (5–6): **nie wolno** zgadywać struktury XML z przykładów w sieci ani na podstawie starego kodu.
- Brak ustalenia korelacji i potwierdzenia wyniku (8–9, 20) blokuje idempotencję eksportu i stan „Import potwierdzony”.
- Brak profilu walut i zaokrągleń (14–15) blokuje akceptację dokumentu roboczego do eksportu (OP-07), zgodnie z [#116](https://github.com/webistapl/GR8B/issues/116).
- Nie blokuje: CRM, oferty, zamówienia, realizacja i dokument roboczy aż do zatwierdzenia (OP-07).

## 4. Scenariusz próby importu (przedmiot TSK-038 #89)

Cel: dowód, że wybrany kanał przyjmuje dokumenty z Gr8B i że wynik da się zinterpretować. Próba na środowisku testowym operatora, na firmach testowych; bez danych produkcyjnych.

**Faza odkrywcza (TSK-038).** Operator lub producent dostarcza syntetyczne próbki przygotowane według legalnej dokumentacji dla zidentyfikowanej wersji i modułów. Próba wymaga zgody właściciela oraz dostępu do dwóch firm testowych. Przed każdym krokiem operator uzupełnia dotyczące go dane z arkusza, a pola opisujące zachowanie importu mogą zostać potwierdzone wynikiem próby. Próbki i niezależnie oczekiwane kwoty zapisujemy wraz ze źródłem. Wyniki służą do potwierdzenia P07 i zatwierdzenia produkcyjnego P06. Ta faza przebiega bez adaptera Gr8B.

**Odbiór integracyjny (TSK-039–042).** Po potwierdzeniu P07, zatwierdzeniu profilu P06 i dostarczeniu adaptera powtarzamy odpowiednie kroki na nieedytowanych plikach z paczki Gr8B. Weryfikujemy także korelację dokumentów, tożsamość ponowień i wyniki per dokument. Dowody obu faz zapisujemy osobno.

| Krok | Czynność | Oczekiwany wynik i dowód |
|---|---|---|
| S1 | Dokument jednopozycyjny, PLN, jedna stawka podatku, bez rabatu. | Dokument przyjęty; zrzut/raport importu; numer i status w Optimie. |
| S2 | Dokument wielopozycyjny z rabatem procentowym i kwotowym pozycji. | Zapisane netto, podatek i brutto oraz różnice względem oczekiwanych kwot próbki. W odbiorze integracyjnym dodatkowe porównanie ze snapshotem Gr8B. |
| S3 | Dokument w walucie obcej. | W próbie odkrywczej zapisane zachowanie kursu, daty i zaokrągleń. W odbiorze integracyjnym potwierdzona zgodność z zatwierdzonym P06. |
| S4 | Dokument z dwoma realizacjami jednego zamówienia. | Pozycje zgodne z wybranymi realizacjami. |
| S5 | Dwie spółki: ten sam numer kontrahenta w obu. | Dokumenty trafiają do właściwych firm Optimy; brak przecieku. |
| S6 | Kontrahent lub towar nieistniejący w Optimie. | Znane zachowanie (odrzucenie lub utworzenie); zapisany komunikat. |
| S7 | Ponowny import tego samego pliku. | Zapisane zachowanie (duplikat/odrzucenie); wpływ na stan eksportu w Gr8B. |
| S8 | Plik z jednym błędnym dokumentem wśród kilku. | Zachowanie częściowego importu; lista przyjętych i odrzuconych. |

**Zapis wyniku:** dla każdego kroku operator, data, wersja Optimy, nazwa pliku i suma kontrolna, wynik (zaimportowany/odrzucony/nieznany), numer w Optimie, rozbieżności i zrzut. Wyniki trafiają do wersjonowanego pliku `optima-import-trial-<data>.md` w repozytorium (bez danych osobowych i sekretów) oraz do komentarza w [#89](https://github.com/webistapl/GR8B/issues/89).

## 5. Kontrakt wersjonowany

Po wypełnieniu arkusza właściciel Optimy zatwierdza kolejną wersję tego dokumentu (0.2, 1.0). Zmiana wersji Optimy, schematu lub profilu tworzy nowy wiersz historii, a eksport zapisuje wersję profilu w manifeście paczki.

| Wersja | Data | Zmiana | Zatwierdził |
|---|---|---|---|
| 0.1 | 2026-12-16 | Szkic arkusza i scenariusza; brak potwierdzeń. | Nie zatwierdzono |

## 6. Kolejne kroki

1. Przekazać arkusz właścicielowi Optimy i operatorowi księgowości; ustalić termin.
2. Uzyskać legalną specyfikację formatu od Comarch (kanał partnerski).
3. Po wypełnieniu wierszy 1–10 uzgodnić z Codexem odbiór i zależności TSK-038/039.
