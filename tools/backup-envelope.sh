#!/usr/bin/env bash
# Szyfrowana kopia CMS. Klucz prywatny jest potrzebny wyłącznie do odtworzenia.
set -euo pipefail
umask 077

usage() {
    printf '%s\n' 'Użycie: backup-envelope.sh seal INPUT.tar OUTPUT.cms RECIPIENT.pem' \
        '        backup-envelope.sh open INPUT.cms OUTPUT.tar RECIPIENT.pem PRIVATE-KEY.pem' >&2
    exit 2
}

[[ $# -ge 4 ]] || usage
operation=$1 input=$2 output=$3 certificate=$4
case $operation in
    seal) [[ $# -eq 4 ]] || usage ;;
    open) [[ $# -eq 5 ]] || usage ;;
    *) usage ;;
esac
[[ -f $input && -s $input && -f $certificate ]] || usage
if [[ -e $output || -L $output ]]; then
    printf '%s\n' 'Docelowy plik już istnieje.' >&2
    exit 2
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
