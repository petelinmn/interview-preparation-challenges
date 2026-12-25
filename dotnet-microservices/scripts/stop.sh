#!/usr/bin/env bash
# Останавливает сервисы, запущенные ./scripts/start.sh (только их, по pid-файлам).
cd "$(dirname "$0")/.."
for f in .run/*.pid; do
  [[ -f "$f" ]] || continue
  pid=$(cat "$f")
  winpid=$(cat "/proc/$pid/winpid" 2>/dev/null || true)
  if [[ -n "$winpid" ]]; then taskkill //PID "$winpid" //F > /dev/null 2>&1 || true
  else kill "$pid" 2>/dev/null || true; fi
  rm -f "$f"
  echo "остановлен $(basename "$f" .pid)"
done
