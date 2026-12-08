#!/bin/sh
# Запускає k6 у Docker проти API на localhost:5080 і паралельно кожні 2 с записує
# завантаження CPU та пам'ять процесу API (ps) і контейнера SQL Server (docker stats).
# Використання: ./run-load.sh before|after
set -e
cd "$(dirname "$0")"
LABEL=${1:?label}
OUT=results/$LABEL
mkdir -p "$OUT"
TOKEN=$(./get-token.sh dispatcher1)
API_PID=$(pgrep -f 'Kpz.Lab3.Api' | head -1)

(
  echo "time,api_cpu_pct,api_rss_mb,sql_cpu_pct"
  while true; do
    api=$(ps -o %cpu=,rss= -p "$API_PID" | awk '{printf "%s,%.0f", $1, $2/1024}')
    sql=$(docker stats --no-stream --format '{{.CPUPerc}}' kpz-sql | tr -d '%')
    echo "$(date +%T),$api,$sql"
    sleep 2
  done
) > "$OUT/resources.csv" &
SAMPLER=$!
trap 'kill $SAMPLER 2>/dev/null' EXIT

docker run --rm -i -e TOKEN="$TOKEN" -v "$PWD:/scripts" grafana/k6:1.3.0 run \
  --summary-export "/scripts/$OUT/summary.json" /scripts/requests-load.js 2>&1 | tee "$OUT/k6-output.txt"
