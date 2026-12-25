#!/usr/bin/env bash
# Запускает сценарий k6 из образа grafana/k6 (устанавливать k6 не нужно).
# Использование (из dotnet-microservices/):  ./scripts/k6.sh checkout [доп. аргументы k6]
# Docker Desktop (Windows/macOS): контейнер ходит на хост по host.docker.internal. На Linux укажи BASE_URL/MOCK_URL сам.
set -euo pipefail
cd "$(dirname "$0")/.."
export MSYS_NO_PATHCONV=1
scenario="${1:?укажи сценарий: browse | search | basket | checkout | payment-outage | spike}"; shift || true
HOST="${K6_TARGET_HOST:-host.docker.internal}"
mkdir -p loadtests/results
docker run --rm -i --add-host=host.docker.internal:host-gateway \
  -e "BASE_URL=${BASE_URL:-http://$HOST:5000/api}" -e "MOCK_URL=${MOCK_URL:-http://$HOST:5008}" \
  -e PEAK_RPS -e PRODUCTS -e STOCK -e USERS \
  -v "$PWD/loadtests:/scripts" grafana/k6 run --quiet --summary-export="/scripts/results/$scenario.json" "/scripts/$scenario.js" "$@"
