#!/usr/bin/env bash
set -euo pipefail
umask 077
root=$(cd "$(dirname "$0")/../.." && pwd)
tool="$root/tools/backup-envelope.sh"
sandbox=$(mktemp -d)
trap 'rm -rf -- "$sandbox"' EXIT
cd "$sandbox"

sha() { local d; d=$(openssl dgst -sha256 -r "$1"); printf '%s' "${d%% *}"; }
# Odmowa: kod różny od zera i brak opublikowanego pliku.
refuses_open() {
    local input=$1 output=$2; shift 2
    if "$tool" open "$input" "$output" "$@" 2>/dev/null; then
        printf 'Oczekiwano odmowy dla %s\n' "$input" >&2
        exit 1
    fi
    test ! -e "$output"
    if compgen -G "$output.partial.*" >/dev/null; then exit 1; fi
}

openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=isolated-backup-test' \
    -keyout key.pem -out recipient.pem 2>/dev/null
printf 'synthetic database archive\n' > synthetic.tar
sealed_sum=$("$tool" seal synthetic.tar sealed.cms recipient.pem)
[[ $sealed_sum == "SHA-256 $(sha sealed.cms)" ]]
"$tool" open sealed.cms verified.tar recipient.pem key.pem "$(sha sealed.cms)"
cmp synthetic.tar verified.tar
! grep -aqF 'synthetic database archive' sealed.cms
if "$tool" seal synthetic.tar sealed.cms recipient.pem 2>/dev/null; then exit 1; fi

# Suma zapisana przez operatora jest wymagana i musi się zgadzać.
refuses_open sealed.cms no-sum.tar recipient.pem key.pem
refuses_open sealed.cms bad-format.tar recipient.pem key.pem not-a-sum
refuses_open sealed.cms other-sum.tar recipient.pem key.pem "$(sha synthetic.tar)"

# Ucięta i zmieniona kopia GCM: suma podana dla tych samych bajtów, więc odmowa
# wynika ze sprawdzenia tagu lub struktury, a nie z kontroli sumy.
size=$(wc -c < sealed.cms)
dd if=sealed.cms of=corrupt.cms bs=1 count="$((size - 12))" 2>/dev/null
refuses_open corrupt.cms corrupt.tar recipient.pem key.pem "$(sha corrupt.cms)"
cp sealed.cms changed.cms
offset=$((size - 12))
byte=$(od -An -tu1 -j "$offset" -N1 sealed.cms | tr -d ' ')
printf "\\$(printf '%03o' "$((byte ^ 1))")" | dd of=changed.cms bs=1 seek="$offset" conv=notrunc 2>/dev/null
! cmp -s sealed.cms changed.cms
refuses_open changed.cms changed.tar recipient.pem key.pem "$(sha changed.cms)"

# Poprawny CMS bez uwierzytelnienia (EnvelopedData, AES-256-CBC) dla tego samego
# odbiorcy: openssl cms -decrypt by go przyjął, narzędzie musi odmówić.
openssl cms -encrypt -binary -aes-256-cbc -outform DER \
    -in synthetic.tar -out cbc.cms -recip recipient.pem
openssl cms -decrypt -binary -inform DER -in cbc.cms -out cbc-direct.tar \
    -recip recipient.pem -inkey key.pem
cmp synthetic.tar cbc-direct.tar
refuses_open cbc.cms cbc.tar recipient.pem key.pem "$(sha cbc.cms)"

# AuthEnvelopedData z innym algorytmem niż AES-256-GCM również jest odrzucany.
openssl cms -encrypt -binary -aes-128-gcm -outform DER \
    -in synthetic.tar -out gcm128.cms -recip recipient.pem
refuses_open gcm128.cms gcm128.tar recipient.pem key.pem "$(sha gcm128.cms)"

openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=wrong-backup-recipient' \
    -keyout other-key.pem -out other.pem 2>/dev/null
refuses_open sealed.cms wrong.tar other.pem other-key.pem "$(sha sealed.cms)"
printf 'Zweryfikowano szyfrowanie, zgodność odtworzenia, sumę operatora, odmowę nadpisania, uszkodzenie, CMS bez GCM i obcy klucz.\n'
