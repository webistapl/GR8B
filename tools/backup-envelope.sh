#!/usr/bin/env bash
# Szyfrowana kopia CMS. Klucz prywatny jest potrzebny wyłącznie do odtworzenia.
set -euo pipefail
umask 077

usage() {
    printf '%s\n' 'Użycie: backup-envelope.sh seal INPUT.tar OUTPUT.cms RECIPIENT.pem' \
        '        backup-envelope.sh open INPUT.cms OUTPUT.tar RECIPIENT.pem PRIVATE-KEY.pem EXPECTED-SHA256' >&2
    exit 2
}

fail() {
    printf '%s\n' "$1" >&2
    exit 1
}

sha256_of() {
    local digest
    digest=$(openssl dgst -sha256 -r "$1")
    printf '%s\n' "${digest%% *}"
}

# Odszyfrowanie przyjmuje wyłącznie CMS AuthEnvelopedData z AES-256-GCM. Ogólne
# openssl cms -decrypt obsługuje również EnvelopedData (np. AES-CBC) bez tagu
# uwierzytelnienia, dlatego typ i algorytm treści są sprawdzane przed odszyfrowaniem.
# Analizowany jest początek pliku: nagłówek, odbiorcy i algorytm poprzedzają szyfrogram.
require_auth_enveloped_gcm() {
    local structure
    structure=$(head -c 65536 -- "$1" | openssl asn1parse -inform DER -i 2>/dev/null || true)
    awk '
        # Wiersz asn1parse: "offset:d=N hl=.. l=.. prim|cons: TYP :wartość".
        {
            if (!match($0, /d=[0-9]+/)) next
            depth = substr($0, RSTART + 2, RLENGTH - 2) + 0
            object = ""
            if ($0 ~ /prim: +OBJECT +:/) { object = $0; sub(/.*OBJECT +:/, "", object); sub(/ +$/, "", object) }
            kind = $0; sub(/.*(prim|cons): +/, "", kind); sub(/ .*/, "", kind)
        }
        # ContentInfo: SEQUENCE { contentType, [0] AuthEnvelopedData }
        step == 0 { if (depth == 0 && kind == "SEQUENCE") { step = 1; next } exit 1 }
        step == 1 { if (depth == 1 && object == "id-smime-ct-authEnvelopedData") { step = 2; next } exit 1 }
        # AuthEnvelopedData: version, [0] originatorInfo (opcjonalnie), recipientInfos, authEncryptedContentInfo
        step == 2 { if (depth == 3 && kind == "SET") step = 3; next }
        step == 3 { if (depth > 3) next; if (depth == 3 && kind == "SEQUENCE") { step = 4; next } exit 1 }
        # EncryptedContentInfo: contentType, contentEncryptionAlgorithm { algorithm, parameters }
        step == 4 { if (depth == 4 && object == "pkcs7-data") { step = 5; next } exit 1 }
        step == 5 { if (depth == 4 && kind == "SEQUENCE") { step = 6; next } exit 1 }
        step == 6 { if (depth == 5 && object == "aes-256-gcm") { found = 1; exit 0 } exit 1 }
        END { exit found ? 0 : 1 }
    ' <<<"$structure" || fail 'Kopia nie jest kopertą CMS AuthEnvelopedData z AES-256-GCM. Odtworzenie przerwane.'
}

[[ $# -ge 4 ]] || usage
operation=$1 input=$2 output=$3 certificate=$4
case $operation in
    seal) [[ $# -eq 4 ]] || usage ;;
    open) [[ $# -eq 6 ]] || usage ;;
    *) usage ;;
esac
[[ -f $input && -s $input && -f $certificate ]] || usage
if [[ -e $output || -L $output ]]; then
    printf '%s\n' 'Docelowy plik już istnieje.' >&2
    exit 2
fi

if [[ $operation == open ]]; then
    # Do szyfrowania wystarcza certyfikat publiczny, więc poprawny tag GCM nie
    # potwierdza nadawcy. Pochodzenie potwierdza suma zapisana przy utworzeniu kopii
    # w dzienniku operatora i odczytana niezależnie od magazynu z plikiem.
    expected=$(printf '%s' "$6" | tr '[:upper:]' '[:lower:]')
    [[ $expected =~ ^[0-9a-f]{64}$ ]] || fail 'Oczekiwana suma SHA-256 musi mieć 64 znaki szesnastkowe.'
    [[ $(sha256_of "$input") == "$expected" ]] || fail 'Suma SHA-256 kopii nie zgadza się z zapisem operatora. Odtworzenie przerwane.'
    require_auth_enveloped_gcm "$input"
fi

# Plik końcowy jest publikowany dopiero po udanym szyfrowaniu lub sprawdzeniu tagu GCM.
# Katalog docelowy musi być zaufany i dostępny tylko dla operatora.
temporary=$(mktemp "${output}.partial.XXXXXXXX")
trap 'rm -f -- "$temporary"' EXIT
if [[ $operation == seal ]]; then
    openssl cms -encrypt -binary -stream -aes-256-gcm -outform DER \
        -in "$input" -out "$temporary" -recip "$certificate"
else
    openssl cms -decrypt -binary -inform DER \
        -in "$input" -out "$temporary" -recip "$certificate" -inkey "$5"
fi
test -s "$temporary"
ln -- "$temporary" "$output"
if [[ $operation == seal ]]; then
    # Sumę zapisz w dzienniku operatora; odtworzenie jej wymaga.
    printf 'SHA-256 %s\n' "$(sha256_of "$output")"
fi
