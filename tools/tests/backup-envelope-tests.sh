#!/usr/bin/env bash
set -euo pipefail
umask 077
root=$(cd "$(dirname "$0")/../.." && pwd)
sandbox=$(mktemp -d)
trap 'rm -rf -- "$sandbox"' EXIT
cd "$sandbox"
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=isolated-backup-test' \
    -keyout key.pem -out recipient.pem 2>/dev/null
printf 'synthetic database archive\n' > synthetic.tar
"$root/tools/backup-envelope.sh" seal synthetic.tar sealed.cms recipient.pem
"$root/tools/backup-envelope.sh" open sealed.cms verified.tar recipient.pem key.pem
cmp synthetic.tar verified.tar
! grep -aqF 'synthetic database archive' sealed.cms
if "$root/tools/backup-envelope.sh" seal synthetic.tar sealed.cms recipient.pem 2>/dev/null; then exit 1; fi
cp sealed.cms corrupt.cms
# Usuń bajty końca kopii, żeby sprawdzić, czy błąd nie publikuje pliku do odtworzenia.
size=$(wc -c < corrupt.cms)
dd if=sealed.cms of=corrupt.cms bs=1 count="$((size - 12))" 2>/dev/null
if "$root/tools/backup-envelope.sh" open corrupt.cms corrupt.tar recipient.pem key.pem 2>/dev/null; then exit 1; fi
test ! -e corrupt.tar
python3 - <<'PYTEST'
from pathlib import Path
data = bytearray(Path("sealed.cms").read_bytes())
data[-12] ^= 1
Path("changed.cms").write_bytes(data)
PYTEST
if "$root/tools/backup-envelope.sh" open changed.cms changed.tar recipient.pem key.pem 2>/dev/null; then exit 1; fi
test ! -e changed.tar
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=wrong-backup-recipient' \
    -keyout other-key.pem -out other.pem 2>/dev/null
if "$root/tools/backup-envelope.sh" open sealed.cms wrong.tar other.pem other-key.pem 2>/dev/null; then exit 1; fi
test ! -e wrong.tar
printf 'Zweryfikowano szyfrowanie, zgodność odtworzenia, odmowę nadpisania, uszkodzenie i obcy klucz.\n'
