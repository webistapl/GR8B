#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
sandbox=$(mktemp -d)
trap 'rm -rf -- "$sandbox"' EXIT
mkdir "$sandbox/bin"
cat > "$sandbox/bin/curl" <<'STUB'
#!/usr/bin/env bash
printf '%s' "${TEST_HTTP_STATUS:=200}"
exit "${TEST_CURL_EXIT:=0}"
STUB
cat > "$sandbox/bin/df" <<'STUB'
#!/usr/bin/env bash
printf 'Filesystem 1024-blocks Used Available Capacity Mounted on\nfixture 100 80 %s 80%% /\n' "${TEST_FREE_KIB:=20}"
STUB
chmod +x "$sandbox/bin/"*
export PATH="$sandbox/bin:$PATH"
export GR8B_MONITOR_HEALTH_URL=https://staging.example.test/health/ready
export GR8B_MONITOR_CURL_CONFIG="$sandbox/curl.conf"
export GR8B_MONITOR_DISK_PATH="$sandbox" GR8B_MONITOR_MIN_FREE_KIB=20
export GR8B_MONITOR_BACKUP_MARKER="$sandbox/backup.marker" GR8B_MONITOR_MAX_BACKUP_AGE_SECONDS=60
touch "$GR8B_MONITOR_CURL_CONFIG"
now=$(date +%s)
printf '%s\n' "$now" > "$GR8B_MONITOR_BACKUP_MARKER"

expect() {
    local expected_status=$1 expected_result=$2 output status=0
    output=$("$root/tools/staging-monitor.sh") || status=$?
    [[ $status == "$expected_status" ]]
    grep -Fq "$expected_result" <<< "$output"
    ! grep -Fq 'staging.example.test' <<< "$output"
}

expect 0 'level=info check=backup result=fresh'
TEST_HTTP_STATUS=503 expect 1 'level=alert check=health result=unavailable'
TEST_CURL_EXIT=7 expect 1 'level=alert check=health result=unavailable'
TEST_FREE_KIB=19 expect 1 'level=alert check=disk result=insufficient_or_unreadable'
GR8B_MONITOR_BACKUP_MARKER="$sandbox/absent" expect 1 'level=alert check=backup result=missing'
printf '%s\n' "$((now - 120))" > "$GR8B_MONITOR_BACKUP_MARKER"
expect 1 'level=alert check=backup result=stale'
printf '%s\n' "$((now + 120))" > "$GR8B_MONITOR_BACKUP_MARKER"
expect 1 'level=alert check=backup result=invalid_timestamp'
printf 'unexpected\n' > "$GR8B_MONITOR_BACKUP_MARKER"
expect 1 'level=alert check=backup result=invalid_timestamp'
GR8B_MONITOR_MAX_BACKUP_AGE_SECONDS=0 expect 2 'level=error check=config result=invalid'
printf '9 przypadków monitoringu zaliczonych.\n'
