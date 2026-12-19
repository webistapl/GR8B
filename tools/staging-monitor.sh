#!/usr/bin/env bash
# TSK-062: odczyt stanu stagingu, dysku i ostatniej potwierdzonej kopii.
set -euo pipefail

health_url=${GR8B_MONITOR_HEALTH_URL:-}
curl_config=${GR8B_MONITOR_CURL_CONFIG:-}
disk_path=${GR8B_MONITOR_DISK_PATH:-}
min_free_kib=${GR8B_MONITOR_MIN_FREE_KIB:-}
backup_marker=${GR8B_MONITOR_BACKUP_MARKER:-}
max_backup_age=${GR8B_MONITOR_MAX_BACKUP_AGE_SECONDS:-}

timestamp=$(date -u +%Y-%m-%dT%H:%M:%SZ)
run_id="$timestamp-$$"
log() {
    printf 'time=%s run_id=%s level=%s check=%s result=%s\n' "$timestamp" "$run_id" "$1" "$2" "$3"
}

if [[ $health_url != https://* || $curl_config != /* || ! -r $curl_config ||
      $disk_path != /* || ! -d $disk_path || $backup_marker != /* ||
      ! $min_free_kib =~ ^[1-9][0-9]{0,11}$ || ! $max_backup_age =~ ^[1-9][0-9]{0,8}$ ]]; then
    log error config invalid
    exit 2
fi

failed=0
if status=$(curl --disable --config "$curl_config" --silent --output /dev/null --write-out '%{http_code}' \
    --connect-timeout 5 --max-time 12 --no-insecure --no-location --proto '=https' --url "$health_url" 2>/dev/null) && [[ $status == 200 ]]; then
    log info health ready
else
    log alert health unavailable
    failed=1
fi

if available=$(LC_ALL=C df -Pk "$disk_path" | awk 'NR == 2 {print $4}') &&
    [[ $available =~ ^[0-9]{1,14}$ ]] && (( 10#$available >= min_free_kib )); then
    log info disk enough_space
else
    log alert disk insufficient_or_unreadable
    failed=1
fi

now=$(date +%s)
if [[ ! -r $backup_marker ]]; then
    log alert backup missing
    failed=1
elif ! IFS= read -r last_verified < "$backup_marker" ||
    [[ ! $last_verified =~ ^[1-9][0-9]{0,10}$ ]] || (( last_verified > now )); then
    log alert backup invalid_timestamp
    failed=1
elif (( now - last_verified > max_backup_age )); then
    log alert backup stale
    failed=1
else
    log info backup fresh
fi

exit "$failed"
