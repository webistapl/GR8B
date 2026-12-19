# Zakupy projektu (US-022, TSK-043, TSK-044)

Zakres: zamówienie zakupu z jawnymi relacjami, kontrolą zapotrzebowania, dziennikiem potwierdzeń i ochroną historii. Przyjęcia (US-023), księgowanie faktur zakupu, zakupy zbiorcze wielu projektów i intercompany są poza zakresem.

## Model (zmiana istniejących tabel `PurchOrder` / `PurchOrderLine`)

Tabele z modelu bazowego zostały rozszerzone w miejscu (start z pustej bazy PostgreSQL, bez ETL; migracja `PurchaseOrders` zakłada puste tabele — przy starych wierszach FK się nie utworzą):

- Nagłówek: `DataAreaId` (spółka), numer z numeracji `PUR` spółki (unikalny w spółce), dostawca (FK do `VendTable`; dostawcy nie mają spółki), projekt (złożony FK spółka+projekt), waluta (FK), `PurchOrderStatus` jako stabilny kod (0 robocze, 1 potwierdzone, 2 zmiana warunków, 3 anulowane, CHECK), `RequestKey` (idempotencja), autor, token wersji (xmin).
- Pozycja: FK do nagłówka, kartoteki (`ItemId` jest teraz `bigint` z FK) i jednostki; jednostka pochodzi z kartoteki; opcjonalne zapotrzebowanie `RefSalesOrderLine` (FK do pozycji zamówienia sprzedaży); `QtyCancelled`; CHECK: ilość > 0, `QtyCancelled + QtyRecieved <= QtyOrdered`, ceny i rabaty nieujemne. Kwoty netto, `decimal`; rabat procentowy przed kwotowym; podatek poza zakresem (P06).
- Dziennik `PurchOrderConfirmation` (+ pozycje): niezmienna migawka warunków z chwili potwierdzenia, numer wersji, `RequestKey`. Dziennik `PurchOrderChange`: ponowne otwarcie warunków, anulowanie niewykonanej części i anulowanie szkicu — zawsze z powodem.

## Reguły

- Dostawca, projekt (aktywny, ta sama spółka), waluta i kartoteka muszą istnieć; zapis z jednym błędem jest odrzucany w całości.
- **Zapotrzebowanie** to pozycja potwierdzonego, niezanulowanego zamówienia sprzedaży tego samego projektu i spółki. Zakup może też nie mieć zapotrzebowania sprzedażowego (jawnie „bez zapotrzebowania"). Łączna ilość zleconych (nieanulowanych) zakupów do jednego zapotrzebowania nie przekroczy jego ilości (zamówiono − anulowano na sprzedaży); komunikat pokazuje istniejące przypisania (numery zakupów i ilości). Kontrola idzie po blokadzie zamówienia sprzedaży, więc równoległe zapisy nie przekroczą zapotrzebowania; po blokadzie stan zamówienia sprzedaży, projekt i anulowanie źródła są sprawdzane ponownie (źródło, które przestało być zapotrzebowaniem, daje komunikat). Rezerwacja zakupu to większa z ilości potwierdzonej (niewykonana część ostatniej migawki) i proponowanej (bieżące pozycje): zmniejszenie, usunięcie źródła albo przeniesienie zakupu w „Zmianie warunków” nie zwalnia ilości przed kolejnym potwierdzeniem, a zwiększenie rezerwuje ją od razu.
- Edycja treści tylko w stanie roboczym lub po „zmianie warunków"; po potwierdzeniu pozycji nie usuwa się, a ilość nie spada poniżej przyjętej i anulowanej. Zmiany kontroluje token wersji.
- Po zapisaniu przyjęcia lub anulowania nie można przenieść historii na inny projekt, dostawcę, walutę, towar lub źródło zapotrzebowania. Odwrócenie ilości nie usuwa tej historii. Zmiana jednostki w kartotece nie zmienia jednostki historycznej pozycji; zmiana ceny i pozostałej ilości pozostaje możliwa przez rewizję. Edycja samych pozycji aktualizuje token wersji nagłówka i jest serializowana względem przyjęć i odwróceń.
- Potwierdzenie zapisuje migawkę (wersja 1, 2, …) i jest idempotentne po `RequestKey`. Zmiana warunków = ponowne otwarcie z powodem, edycja i kolejne potwierdzenie; poprzednie wersje pozostają niezmienione.
- Anulować można tylko niewykonaną część: ilość ≤ zamówiono − przyjęto − anulowano, a w „Zmianie warunków” także ≤ niewykonana część ostatniego potwierdzenia (pozycji jeszcze niepotwierdzonej nie anuluje się); wymagany powód; serializacja blokadą wiersza zamówienia zakupu (ten sam mechanizm obsłuży przyjęcia z US-023).
- Zakup nie tworzy faktury, wykonania sprzedaży ani dokumentu roboczego rozliczenia i nie zmienia ilości rozliczalnej sprzedaży.

## Prawa

Katalog praw operacji uzupełniono o `PurchaseOrder.Maintain` (tworzenie, edycja, anulowanie szkicu) i `PurchaseOrder.Confirm` (potwierdzenie, zmiana warunków, anulowanie reszty). To propozycja do uzgodnienia z właścicielem procesu (specyfikacja nie wymienia praw zakupowych); domyślnie odmowa. Stary, niezabezpieczony scaffold `PurchOrdersController` został zastąpiony kontrolerem ze spółką, serwisem i prawami.

Testy: `PostgreSqlPurchaseOrderTests`.

## Przyjęcia zakupu (US-023, TSK-045, TSK-046)

- **Dziennik przyjęć** `PurchOrderReceipt`: przyjęcie części pozycji potwierdzonego zamówienia (ilość, data biznesowa, odnośnik do dokumentu, uwagi, autor, `RequestKey` — ponowienie z tym samym kluczem nie dubluje przyjęcia). Wpis jest tylko dopisywany. Przyjęcie podnosi `QtyRecieved` pozycji pod blokadą wiersza zamówienia zakupu (ta sama co anulowanie reszty), więc równoległe przyjęcia i anulowania nie przekroczą `zamówiono − anulowano − przyjęto`. Nadprzyjęcie jest odrzucane z podaniem stanu ilości. Zamówienie robocze i w zmianie warunków nie przyjmuje.
- **Odwrócenie** `PurchOrderReceiptReversal`: jedno na przyjęcie (unikalność w bazie), z powodem i autorem; zwalnia ilość, a wpis przyjęcia zostaje w dzienniku. Powtórzenie lub równoległe odwrócenie nie zmienia ilości drugi raz.
- **Sprzedaż bez zmian:** przyjęcie nie tworzy wykonania sprzedaży, dokumentu rozliczeniowego ani faktury i nie zmienia ilości rozliczalnej klienta (jedynym źródłem jest zaakceptowane potwierdzenie realizacji, zob. `order-confirmation.md`).
- **Miary projektu** (`PurchOrders/ProjectMeasures`), osobno dla waluty, kartoteki i jednostki (nie sumuję różnych walut, kartotek ani jednostek):
  - **zobowiązanie** wynika z **ostatniego potwierdzenia** każdego zamówienia: projekt, waluta, ilość, kwota netto (z rabatami), kartoteka i jednostka z niezmiennej migawki — przeniesienie zakupu do innego projektu, waluty lub kartoteki w „Zmianie warunków” nie przenosi zobowiązania przed potwierdzeniem. Anulowana i przyjęta ilość pochodzi z rzeczywistych pozycji. Otwarte zobowiązanie to kwota potwierdzona × niewykonana część, łączne to kwota potwierdzona bez anulowanej części;
  - **plan bez potwierdzenia**: wartość pozycji szkiców, które nigdy nie były potwierdzone. Nie jest zobowiązaniem;
  - **zmiana w przygotowaniu**: dla zamówień w stanie „Zmiana warunków” wartość propozycji pod jej kluczem (bieżący projekt, waluta, kartoteka, jednostka) minus wartość potwierdzona pod kluczem migawki. Przy zmianie klucza stary klucz (i projekt) ma wartość ujemną, a nowy dodatnią. Nie jest zobowiązaniem, dopóki nie zostanie potwierdzona.

  Zobowiązanie ≠ przyjęcie ≠ rozliczenie z dostawcą (kolumna „nie dotyczy”: fakturowanie zakupów jest poza zakresem). **Brak kosztu i marży** — wycena operacyjna przyjęć (bramka P08) nie jest uzgodniona, więc nie wyceniam przyjętej ilości.
- **Prawa (propozycja):** `PurchaseReceipt.Register` (przyjęcie) i `PurchaseReceipt.Reverse` (odwrócenie) — osobne, domyślnie odmowa.
- Migracja `PurchaseReceipts` (bez zmian w istniejących tabelach). Testy: `PostgreSqlPurchaseReceiptTests` (częściowe `PostgreSqlPurchaseOrderTests`).
- Otwarte: P08 (wycena przyjęć i koszt operacyjny w projekcie) — zadanie TSK-046 dostarcza tylko rozdzielone miary ilościowe i zobowiązanie; zasady wyceny do uzgodnienia z właścicielem procesu.
