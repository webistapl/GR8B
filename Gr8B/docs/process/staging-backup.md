# Szyfrowana kopia stagingu

Dotyczy [TSK-061](https://github.com/webistapl/GR8B/issues/112). Uzupełnia [staging i odtworzenie](staging-ovh.md). Procedura rozdziela utworzenie szyfrowanego artefaktu, składowanie poza VPS i odbiór odtworzenia.

## Zakres kopii

1. Wyznacz punkt spójności dla bazy i plików. Jeżeli instancja zapisuje pliki poza bazą, na czas spójnej kopii zatrzymaj te zapisy albo użyj uzgodnionego, przetestowanego mechanizmu snapshotów.
2. Umieść dump PostgreSQL (`pg_dump -Fc`), klucze Data Protection, wymagane pliki biznesowe oraz metadane odtworzenia w prywatnym katalogu eksportu. Metadane wymieniają SHA obrazu, wersję PostgreSQL, czas i identyfikator środowiska oraz wersje migracji. Spis plików wskazuje wolumeny objęte kopią. Konfigurację z sekretami odtwarzaj z osobnego magazynu operatora.
3. Na hoście wykonującym kopię trzymaj certyfikat publiczny operatora odtworzenia. Potwierdź jego odcisk niezależnym kanałem. Klucz prywatny przechowuj poza serwerem aplikacji, z zachowaniem możliwości odszyfrowania kopii z okresu retencji.

Na chronionym systemie plików poza checkoutem, przy ustawionych ścieżkach `PRIVATE_DIR`, `EXPORT_DIR` i `RECIPIENT_CERT`:

```sh
umask 077
tar -cf "$PRIVATE_DIR/backup.tar" -C "$EXPORT_DIR" .
tools/backup-envelope.sh seal "$PRIVATE_DIR/backup.tar" "$PRIVATE_DIR/backup.cms" "$RECIPIENT_CERT"
```

Skrypt wymaga OpenSSL z obsługą CMS AES-256-GCM. Docelowy katalog musi być zaufany i dostępny wyłącznie dla operatora. Po poprawnym szyfrowaniu wynik jest publikowany jako nowy plik, a skrypt wypisuje jego sumę SHA-256. Zapisz tę sumę w dzienniku operatora razem z nazwą kopii. Odtworzenie bez niej nie jest możliwe. Usuń robocze pliki jawne z chronionego katalogu zgodnie z polityką środowiska.

## Kopia poza VPS

Prześlij zaszyfrowany plik do uzgodnionego magazynu poza serwerem aplikacji. Użyj nazwy zawierającej środowisko, datę i identyfikator kopii. Porównaj SHA-256 lub sprawdzoną sumę zwróconą przez magazyn z sumą zapisaną w dzienniku operatora. Zapisz identyfikator obiektu i czas w dzienniku operatora. Dopiero po potwierdzeniu obiektu aktualizuj znacznik używany przez [monitor](https://github.com/webistapl/GR8B/issues/113). Zweryfikuj, że operator odtworzenia może niezależnie odczytać kopię.

Dobór częstotliwości, przechowywania generacji i ewentualnego WAL wynika z uzgodnionego RPO. Codzienny dump może być za rzadki dla wymagań operacyjnych. Budżet, właściciel magazynu, retencja, uprawnienia usuwania i kanał alertów wymagają zatwierdzenia. Kopia na drugim wolumenie tego samego VPS nie spełnia warunku kopii poza VPS.

## Odtworzenie

Pobierz plik. Sumę SHA-256 odczytaj z dziennika operatora, a nie z magazynu, z którego pochodzi plik. W świeżym, prywatnym środowisku odtworzeniowym:

```sh
umask 077
tools/backup-envelope.sh open "$PRIVATE_DIR/download.cms" "$PRIVATE_DIR/restored.tar" "$RECIPIENT_CERT" "$RECOVERY_PRIVATE_KEY" "$EXPECTED_SHA256"
tar -tf "$PRIVATE_DIR/restored.tar"
```

Skrypt przed odszyfrowaniem sprawdza sumę oraz to, że plik jest kopertą CMS AuthEnvelopedData z algorytmem AES-256-GCM. Odrzuca inne typy i algorytmy, w tym EnvelopedData z AES-CBC, które `openssl cms -decrypt` przyjąłby bez uwierzytelnienia. Plik jest publikowany dopiero po poprawnym sprawdzeniu tagu GCM. Tag GCM potwierdza integralność szyfrogramu, ale nie nadawcę: kopię może zaszyfrować każdy, kto ma certyfikat publiczny. Pochodzenie potwierdza zgodność z sumą z dziennika operatora. Wypakuj zatwierdzone archiwum do pustego katalogu. Zastosuj [procedurę restore](staging-ovh.md), porównaj bazę i pliki, sprawdź logowanie i zanotuj faktyczny czas z przygotowaniem środowiska. Próba na danych syntetycznych nie obejmuje retencji dostawcy, odczytu po utracie VPS ani RTO przy produkcyjnej wielkości bazy.

## Dowód lokalny

17 grudnia 2026 na macOS ARM64 wykonano szyfrowanie dumpa PostgreSQL 17 i archiwum kluczy Data Protection. Zaszyfrowany plik skopiowano do oddzielnego katalogu próbnego, odszyfrowano i potwierdzono zgodność obu plików wejściowych. Świeży projekt Compose odtworzył jedną migrację auth, dziewięć ERP, konto testowe i spółki DEV1 oraz DEV2. Logowanie przez HTTPS przeszło. Od dumpa przez szyfrowanie i odtworzenie do próby HTTP minęło 17 sekund dla bazy syntetycznej. Osobne testy potwierdziły odmowę użycia obcego klucza, nadpisania pliku oraz odtworzenia uciętej lub zmienionej kopii. Oddzielny katalog próbny znajdował się na tym samym hoście.
