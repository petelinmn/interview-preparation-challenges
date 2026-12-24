#!/usr/bin/env bash
# Общие функции проверок учебника. Подключается из check.sh урока: source "$(dirname "$0")/../lib.sh"
#
# Каждое упражнение проверяется в своём временном namespace (tut-<урок>-e<N>-<случайное>, метка tut.verify=1),
# который удаляется после проверки. Манифесты берутся из exercises/ (твои) или из solutions/ (SOLUTION=1).

set -u
# Git Bash на Windows иначе превращает аргументы вида /usr/... в пути Windows
export MSYS_NO_PATHCONV=1

LESSON_DIR="$(cd "$(dirname "$0")" && pwd)"
LESSON_ID="$(basename "$LESSON_DIR" | cut -d_ -f1)"
if [ "${SOLUTION:-}" = "1" ]; then DIR="$LESSON_DIR/solutions"; else DIR="$LESSON_DIR/exercises"; fi
RUN_ID="$RANDOM"
PASSED=0
FAILED=0
ONLY="${1:-}"
NS=""

# --- защита от запуска на «боевом» кластере ---
guard_context() {
  local ctx
  ctx="$(kubectl config current-context 2>/dev/null)"
  case "$ctx" in
    kind-*|docker-desktop|minikube|rancher-desktop|k3d-*) ;;
    *) echo "Контекст '$ctx' не похож на учебный (kind-*, docker-desktop, minikube...)."
       echo "Переключись: kubectl config use-context kind-learn  (или задай TUT_ALLOW_CONTEXT=1 на свой риск)"
       [ "${TUT_ALLOW_CONTEXT:-}" = "1" ] || exit 2 ;;
  esac
}

fail() { echo "    FAIL: $*"; exit 1; }

assert_eq() { # описание ожидаемое фактическое
  [ "$2" = "$3" ] || fail "$1: ожидалось '$2', получено '$3'"
}

assert_contains() { # описание подстрока текст
  case "$3" in *"$2"*) ;; *) fail "$1: нет '$2' в '$3'" ;; esac
}

assert_not_empty() { # описание значение
  [ -n "$2" ] || fail "$1: пусто"
}

# kubectl в namespace текущего упражнения
k() { kubectl -n "$NS" "$@"; }

# jsonpath: jp pod/hello '{.spec.containers[0].image}'
jp() { kubectl -n "$NS" get "$1" -o "jsonpath=$2" 2>/dev/null; }

# путь для kubectl: в Git Bash на Windows нужен вид C:/..., на Linux/macOS путь не меняется
native_path() { if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else echo "$1"; fi; }

apply() { # файл (внутри exercises/ или solutions/)
  local out
  [ -f "$DIR/$1" ] || fail "нет файла $DIR/$1"
  out="$(kubectl -n "$NS" apply -f "$(native_path "$DIR/$1")" 2>&1)" || fail "kubectl apply $1: $(echo "$out" | tail -3)"
}

apply_k() { # каталог с kustomization.yaml
  local out
  out="$(kubectl -n "$NS" apply -k "$(native_path "$DIR/$1")" 2>&1)" || fail "kubectl apply -k $1: $(echo "$out" | tail -3)"
}

wait_for() { # ресурс условие [таймаут]
  local out
  out="$(kubectl -n "$NS" wait "$1" --for="$2" --timeout="${3:-60s}" 2>&1)" || fail "ожидание $1 ($2): $(echo "$out" | tail -2)"
}

wait_rollout() { # deploy/web [таймаут]
  local out
  out="$(kubectl -n "$NS" rollout status "$1" --timeout="${2:-60s}" 2>&1)" || fail "rollout $1: $(echo "$out" | tail -2)"
}

# ждать значение jsonpath: wait_jp pod/x '{.status.phase}' Succeeded [секунд]
wait_jp() {
  local i=0 max="${4:-60}" v
  while [ "$i" -lt "$max" ]; do
    v="$(jp "$1" "$2")"
    [ "$v" = "$3" ] && return 0
    sleep 1
    i=$((i + 1))
  done
  fail "$1 $2: за ${max}с не стало '$3' (сейчас '$v')"
}

# ждать, пока числовое значение jsonpath станет >= минимума: wait_ge pod/x '{.status.containerStatuses[0].restartCount}' 1 [секунд]
wait_ge() {
  local i=0 max="${4:-60}" v
  while [ "$i" -lt "$max" ]; do
    v="$(jp "$1" "$2")"
    [ "${v:-0}" -ge "$3" ] && return 0
    sleep 1
    i=$((i + 1))
  done
  fail "$1 $2: за ${max}с не достигло $3 (сейчас '${v:-}')"
}

# HTTP-запрос из временного пода: http_get http://web/
http_get() {
  kubectl -n "$NS" run "curl-$RANDOM" --image=busybox:1.37 --restart=Never --rm -i --quiet -- wget -qO- -T 3 "$1" 2>/dev/null
}

# DNS-запрос из временного пода с повторами (CoreDNS сразу после создания объектов бывает не готов): dns_lookup web-1.web
dns_lookup() {
  local i out
  for i in 1 2 3 4; do
    out="$(kubectl -n "$NS" run "dns-$RANDOM" --image=busybox:1.37 --restart=Never --rm -i --quiet -- nslookup "$1" 2>/dev/null)"
    case "$out" in *"Name:"*) echo "$out"; return 0 ;; esac
    sleep 2
  done
  echo "$out"
}

run_exercise() { # номер название функция
  [ -n "$ONLY" ] && [ "$ONLY" != "$1" ] && return 0
  NS="tut-${LESSON_ID}-e$1-$RUN_ID"
  echo "[$1] $2"
  kubectl create namespace "$NS" >/dev/null 2>&1 || { echo "    не удалось создать namespace"; FAILED=$((FAILED + 1)); return 0; }
  kubectl label namespace "$NS" tut.verify=1 >/dev/null 2>&1
  if ( export NS; "$3" ); then
    echo "    PASS"
    PASSED=$((PASSED + 1))
  else
    FAILED=$((FAILED + 1))
  fi
  kubectl delete namespace "$NS" --wait=false >/dev/null 2>&1
}

finish() {
  echo "Итого: $PASSED прошло, $FAILED не прошло"
  [ "$FAILED" -eq 0 ]
}

guard_context
