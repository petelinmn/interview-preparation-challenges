#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply_k 01-overlay/prod
  wait_rollout deploy/prod-web
  assert_eq "replicas" 3 "$(jp deploy/prod-web '{.spec.replicas}')"
  assert_eq "образ" nginx:1.29 "$(jp deploy/prod-web '{.spec.template.spec.containers[0].image}')"
  assert_eq "метка env у Deployment" prod "$(jp deploy/prod-web '{.metadata.labels.env}')"
  assert_eq "метка env в селекторе" prod "$(jp deploy/prod-web '{.spec.selector.matchLabels.env}')"
  assert_eq "селектор Service" prod "$(jp svc/prod-web '{.spec.selector.env}')"
  assert_eq "эндпоинтов" 3 "$(jp endpoints/prod-web '{.subsets[*].addresses[*].ip}' | wc -w | tr -d ' ')"
}

ex2() {
  apply_k 02-generators
  wait_rollout deploy/app 60s
  assert_not_empty "ConfigMap с хешем в имени" "$(k get cm -o name | grep '^configmap/app-config-')"
  local pod
  pod="$(k get pod -l app=app -o jsonpath='{.items[0].metadata.name}')"
  assert_eq "LOG_LEVEL" Debug "$(k exec "$pod" -- printenv LOG_LEVEL)"
  assert_eq "DB_PASSWORD" s3cr3t "$(k exec "$pod" -- printenv DB_PASSWORD)"
}

ex3() {
  apply_k 03-patch
  wait_rollout deploy/api
  local c='{.spec.template.spec.containers[0]'
  assert_eq "requests.memory" 64Mi "$(jp deploy/api "$c.resources.requests.memory}")"
  assert_eq "limits.memory" 128Mi "$(jp deploy/api "$c.resources.limits.memory}")"
  assert_eq "ASPNETCORE_ENVIRONMENT" Production "$(jp deploy/api "$c.env[?(@.name==\"ASPNETCORE_ENVIRONMENT\")].value}")"
}

run_exercise 1 "overlay: префикс, метки, реплики, образ" ex1
run_exercise 2 "configMapGenerator и secretGenerator" ex2
run_exercise 3 "патч Deployment" ex3
finish
