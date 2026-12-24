#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-quota.yaml
  assert_eq "лимит подов" 3 "$(jp resourcequota/pods-quota '{.spec.hard.pods}')"
  assert_eq "лимит ConfigMap" 4 "$(jp resourcequota/pods-quota '{.spec.hard.configmaps}')"
  # квота реально применяется: четвёртый под должен быть отклонён
  local i
  for i in 1 2 3; do
    k run "p$i" --image=busybox:1.37 --restart=Never -- sleep 3600 >/dev/null 2>&1 || fail "под p$i должен создаваться"
  done
  if k run p4 --image=busybox:1.37 --restart=Never -- sleep 3600 >/dev/null 2>&1; then
    fail "четвёртый под создан, а квота должна его отклонить"
  fi
}

ex2() {
  apply 02-limitrange.yaml
  k run bare --image=busybox:1.37 --restart=Never -- sleep 3600 >/dev/null || fail "не создался под без ресурсов"
  assert_eq "request cpu по умолчанию" 50m "$(jp pod/bare '{.spec.containers[0].resources.requests.cpu}')"
  assert_eq "request memory по умолчанию" 32Mi "$(jp pod/bare '{.spec.containers[0].resources.requests.memory}')"
  assert_eq "limit cpu по умолчанию" 200m "$(jp pod/bare '{.spec.containers[0].resources.limits.cpu}')"
  assert_eq "limit memory по умолчанию" 128Mi "$(jp pod/bare '{.spec.containers[0].resources.limits.memory}')"
  if k run big --image=busybox:1.37 --restart=Never --overrides='{"spec":{"containers":[{"name":"big","image":"busybox:1.37","command":["sleep","3600"],"resources":{"limits":{"memory":"512Mi"}}}]}}' >/dev/null 2>&1; then
    fail "под с памятью 512Mi должен быть отклонён (max 256Mi)"
  fi
}

ex3() {
  apply 03-labels.yaml
  assert_eq "env=prod" "a b" "$(k get pods -l env=prod -o name | sed 's#pod/##' | sort | tr '\n' ' ' | sed 's/ $//')"
  assert_eq "tier=web" "a c" "$(k get pods -l tier=web -o name | sed 's#pod/##' | sort | tr '\n' ' ' | sed 's/ $//')"
  assert_eq "prod и не db" "a" "$(k get pods -l 'env in (prod),tier!=db' -o name | sed 's#pod/##')"
  assert_eq "tier in (db,web)" 3 "$(k get pods -l 'tier in (db,web)' -o name | wc -l | tr -d ' ')"
}

run_exercise 1 "ResourceQuota" ex1
run_exercise 2 "LimitRange" ex2
run_exercise 3 "метки и селекторы" ex3
finish
