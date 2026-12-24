#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-portal.yaml
  wait_rollout deploy/portal 90s
  local p='{.spec.template.spec'
  assert_eq "replicas" 2 "$(jp deploy/portal '{.spec.replicas}')"
  assert_eq "maxUnavailable" 0 "$(jp deploy/portal '{.spec.strategy.rollingUpdate.maxUnavailable}')"
  assert_eq "maxSurge" 1 "$(jp deploy/portal '{.spec.strategy.rollingUpdate.maxSurge}')"
  assert_eq "serviceAccountName" portal "$(jp deploy/portal "$p.serviceAccountName}")"
  assert_eq "terminationGracePeriodSeconds" 20 "$(jp deploy/portal "$p.terminationGracePeriodSeconds}")"
  assert_not_empty "readinessProbe" "$(jp deploy/portal "$p.containers[0].readinessProbe.httpGet.path}")"
  assert_not_empty "livenessProbe" "$(jp deploy/portal "$p.containers[0].livenessProbe.httpGet.path}")"
  assert_eq "requests.cpu" 50m "$(jp deploy/portal "$p.containers[0].resources.requests.cpu}")"
  assert_eq "requests.memory" 32Mi "$(jp deploy/portal "$p.containers[0].resources.requests.memory}")"
  assert_eq "limits.memory" 128Mi "$(jp deploy/portal "$p.containers[0].resources.limits.memory}")"
  assert_eq "automountServiceAccountToken" false "$(jp sa/portal '{.automountServiceAccountToken}')"

  assert_eq "эндпоинтов Service" 2 "$(jp endpoints/portal '{.subsets[*].addresses[*].ip}' | wc -w | tr -d ' ')"
  assert_contains "страница через Service" "Orders portal v1" "$(http_get http://portal)"

  local pod
  pod="$(k get pod -l app=portal -o jsonpath='{.items[0].metadata.name}')"
  assert_eq "API_KEY" k-12345 "$(k exec "$pod" -- printenv API_KEY)"
  if k exec "$pod" -- ls /var/run/secrets/kubernetes.io/serviceaccount >/dev/null 2>&1; then
    fail "токен ServiceAccount смонтирован"
  fi

  assert_eq "PDB minAvailable" 1 "$(jp pdb/portal-pdb '{.spec.minAvailable}')"
  assert_eq "CronJob schedule" "0 * * * *" "$(jp cronjob/portal-cleanup '{.spec.schedule}')"
  assert_eq "CronJob concurrencyPolicy" Forbid "$(jp cronjob/portal-cleanup '{.spec.concurrencyPolicy}')"

  # отказоустойчивость: удалили один под — вторая реплика отвечает
  k delete pod "$pod" --wait=false >/dev/null
  assert_contains "ответ при удалённом поде" "Orders portal v1" "$(http_get http://portal)"
  wait_rollout deploy/portal 60s
}

run_exercise 1 "портал: ConfigMap, Secret, Deployment, Service, PDB, CronJob" ex1
finish
