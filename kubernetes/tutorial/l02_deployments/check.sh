#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-web.yaml
  wait_rollout deploy/web
  assert_eq "replicas" 3 "$(jp deploy/web '{.spec.replicas}')"
  assert_eq "образ" nginx:1.28 "$(jp deploy/web '{.spec.template.spec.containers[0].image}')"
  assert_eq "селектор" web "$(jp deploy/web '{.spec.selector.matchLabels.app}')"
  assert_eq "готовых" 3 "$(jp deploy/web '{.status.readyReplicas}')"
  # самовосстановление: удалили под — ReplicaSet создаёт новый
  k delete pod -l app=web --wait=false >/dev/null
  wait_jp deploy/web '{.status.readyReplicas}' 3 60
}

ex2() {
  apply 02-rolling.yaml
  wait_rollout deploy/api
  assert_eq "maxSurge" 1 "$(jp deploy/api '{.spec.strategy.rollingUpdate.maxSurge}')"
  assert_eq "maxUnavailable" 0 "$(jp deploy/api '{.spec.strategy.rollingUpdate.maxUnavailable}')"
  assert_eq "minReadySeconds" 3 "$(jp deploy/api '{.spec.minReadySeconds}')"
  assert_eq "revisionHistoryLimit" 3 "$(jp deploy/api '{.spec.revisionHistoryLimit}')"
  k set image deploy/api api=nginx:1.29 >/dev/null
  wait_rollout deploy/api 90s
  assert_eq "образ после обновления" nginx:1.29 "$(jp deploy/api '{.spec.template.spec.containers[0].image}')"
  k rollout undo deploy/api >/dev/null
  wait_rollout deploy/api 90s
  assert_eq "образ после отката" nginx:1.28 "$(jp deploy/api '{.spec.template.spec.containers[0].image}')"
}

ex3() {
  apply 03-dotnet.yaml
  wait_rollout deploy/orders
  assert_eq "имя порта" http "$(jp deploy/orders '{.spec.template.spec.containers[0].ports[0].name}')"
  assert_eq "порт" 8080 "$(jp deploy/orders '{.spec.template.spec.containers[0].ports[0].containerPort}')"
  assert_eq "grace period" 20 "$(jp deploy/orders '{.spec.template.spec.terminationGracePeriodSeconds}')"
  local pod
  pod="$(k get pod -l app=orders -o jsonpath='{.items[0].metadata.name}')"
  assert_eq "ASPNETCORE_URLS" "http://+:8080" "$(k exec "$pod" -- printenv ASPNETCORE_URLS)"
  assert_eq "ASPNETCORE_ENVIRONMENT" Production "$(k exec "$pod" -- printenv ASPNETCORE_ENVIRONMENT)"
}

ex4() {
  apply 04-recreate.yaml
  wait_rollout deploy/legacy
  assert_eq "тип стратегии" Recreate "$(jp deploy/legacy '{.spec.strategy.type}')"
  assert_eq "готовых" 2 "$(jp deploy/legacy '{.status.readyReplicas}')"
}

run_exercise 1 "Deployment на три копии" ex1
run_exercise 2 "плавное обновление и откат" ex2
run_exercise 3 "Deployment для .NET-сервиса" ex3
run_exercise 4 "стратегия Recreate" ex4
finish
