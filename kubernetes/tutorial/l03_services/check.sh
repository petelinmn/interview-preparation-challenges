#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-clusterip.yaml
  wait_rollout deploy/web
  assert_eq "эндпоинтов" 2 "$(jp endpoints/web '{.subsets[*].addresses[*].ip}' | wc -w | tr -d ' ')"
  assert_contains "ответ nginx через Service" "Welcome to nginx" "$(http_get http://web)"
}

ex2() {
  apply 02-named-port.yaml
  wait_rollout deploy/api
  assert_eq "targetPort" http "$(jp svc/api '{.spec.ports[0].targetPort}')"
  assert_contains "ответ через именованный порт" "Welcome to nginx" "$(http_get http://api:8080)"
}

ex3() {
  apply 03-headless.yaml
  wait_rollout deploy/db
  assert_eq "clusterIP" None "$(jp svc/db '{.spec.clusterIP}')"
  local out
  out="$(dns_lookup db)"
  # в ответе: строка сервера DNS + по одной «Address» на каждый под
  assert_eq "адресов подов в DNS" 2 "$(echo "$out" | grep -c '^Address: 10\.')"
}

ex4() {
  apply 04-fix-selector.yaml
  wait_rollout deploy/shop
  assert_eq "эндпоинтов" 2 "$(jp endpoints/shop '{.subsets[*].addresses[*].ip}' | wc -w | tr -d ' ')"
  assert_contains "ответ" "Welcome to nginx" "$(http_get http://shop)"
}

ex5() {
  apply 05-nodeport.yaml
  wait_rollout deploy/web-np
  assert_eq "тип" NodePort "$(jp svc/web-np '{.spec.type}')"
  local np
  np="$(jp svc/web-np '{.spec.ports[0].nodePort}')"
  [ "${np:-0}" -ge 30000 ] || fail "nodePort не назначен: '$np'"
}

run_exercise 1 "ClusterIP" ex1
run_exercise 2 "именованный порт" ex2
run_exercise 3 "headless и DNS" ex3
run_exercise 4 "чиним селектор" ex4
run_exercise 5 "NodePort" ex5
finish
