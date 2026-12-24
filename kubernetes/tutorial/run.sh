#!/usr/bin/env bash
# Проверка упражнений. Запуск из папки kubernetes/tutorial:
#   ./run.sh l02            проверить урок 2 по твоим манифестам из exercises/
#   ./run.sh l02 3          только упражнение 3
#   SOLUTION=1 ./run.sh l02 проверить эталонные манифесты из solutions/
#   ./run.sh all            все уроки
#   ./run.sh clean          удалить оставшиеся временные namespace (метка tut.verify=1)
cd "$(dirname "$0")" || exit 1

case "${1:-}" in
  "" ) sed -n '2,8p' "$0"; exit 0 ;;
  clean ) kubectl delete namespace -l tut.verify=1 --wait=false; exit 0 ;;
  all )
    rc=0
    for d in l[0-9][0-9]_*/; do
      echo "=== ${d%/}"
      bash "${d}check.sh" || rc=1
    done
    kubectl delete namespace -l tut.verify=1 --wait=false >/dev/null 2>&1
    exit $rc ;;
  * )
    d=$(ls -d "${1}"_*/ 2>/dev/null | head -1)
    [ -n "$d" ] || { echo "нет урока $1"; exit 1; }
    bash "${d}check.sh" "${@:2}" ;;
esac
