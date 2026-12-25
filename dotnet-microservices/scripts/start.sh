#!/usr/bin/env bash
# Запускает все сервисы проекта локально (без Docker). Инфраструктура должна быть поднята:
#   docker compose -f infra/docker-compose.yml up -d
# Использование (из dotnet-microservices/):  ./scripts/start.sh [--no-build]
# Для нагрузочных тестов лимиты шлюза нужно поднять (иначе k6 упрётся в 429):
#   LOADTEST=1 ./scripts/start.sh --no-build
# Логи и pid-файлы лежат в .run/. Остановка: ./scripts/stop.sh
set -euo pipefail
cd "$(dirname "$0")/.."

SERVICES=(Identity Catalog Basket Payment PaymentGateway.Mock Notification Search Ordering Gateway)
PORTS=(5001 5002 5003 5005 5008 5006 5007 5004 5000)

if [[ "${1:-}" != "--no-build" ]]; then
  dotnet build Shop.sln -c Debug --nologo -v q
fi
mkdir -p .run
if [[ "${LOADTEST:-0}" == "1" ]]; then
  export Gateway__RateLimit__PerMinute=100000000 Gateway__RateLimit__AuthPerMinute=100000000
fi

for i in "${!SERVICES[@]}"; do
  name="${SERVICES[$i]}"
  if [[ -f ".run/$name.pid" ]] && kill -0 "$(cat ".run/$name.pid")" 2>/dev/null; then
    echo "$name уже запущен"
    continue
  fi
  (
    cd "src/Shop.$name"
    ASPNETCORE_ENVIRONMENT=Development nohup dotnet "bin/Debug/net10.0/Shop.$name.dll" > "../../.run/$name.log" 2>&1 &
    echo $! > "../../.run/$name.pid"
  )
done

# Ждём готовности: у каждого сервиса есть /health/live (у мока - тоже).
for i in "${!SERVICES[@]}"; do
  name="${SERVICES[$i]}"; port="${PORTS[$i]}"
  for _ in $(seq 1 60); do
    if curl -fs "http://127.0.0.1:$port/health/live" > /dev/null 2>&1; then echo "OK   $name :$port"; continue 2; fi
    sleep 1
  done
  echo "FAIL $name :$port - см. .run/$name.log"; exit 1
done
echo "Всё запущено. Шлюз: http://127.0.0.1:5000"
