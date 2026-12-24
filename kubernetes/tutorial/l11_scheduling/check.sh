#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-node-selector.yaml
  wait_rollout deploy/linux-only
  assert_eq "nodeSelector" linux "$(jp deploy/linux-only '{.spec.template.spec.nodeSelector.kubernetes\.io/os}')"
}

ex2() {
  apply 02-anti-affinity.yaml
  wait_rollout deploy/spread
  local a='{.spec.template.spec.affinity.podAntiAffinity.preferredDuringSchedulingIgnoredDuringExecution[0]'
  assert_eq "weight" 100 "$(jp deploy/spread "$a.weight}")"
  assert_eq "topologyKey" kubernetes.io/hostname "$(jp deploy/spread "$a.podAffinityTerm.topologyKey}")"
  assert_eq "селектор" spread "$(jp deploy/spread "$a.podAffinityTerm.labelSelector.matchLabels.app}")"
  assert_eq "готовых реплик" 2 "$(jp deploy/spread '{.status.readyReplicas}')"
}

ex3() {
  apply 03-toleration.yaml
  wait_for pod/tolerant condition=Ready
  local t='{.spec.tolerations[?(@.key=="dedicated")]'
  assert_eq "operator" Equal "$(jp pod/tolerant "$t.operator}")"
  assert_eq "value" gpu "$(jp pod/tolerant "$t.value}")"
  assert_eq "effect" NoSchedule "$(jp pod/tolerant "$t.effect}")"
}

ex4() {
  apply 04-spread.yaml
  wait_rollout deploy/even
  local c='{.spec.template.spec.topologySpreadConstraints[0]'
  assert_eq "maxSkew" 1 "$(jp deploy/even "$c.maxSkew}")"
  assert_eq "topologyKey" kubernetes.io/hostname "$(jp deploy/even "$c.topologyKey}")"
  assert_eq "whenUnsatisfiable" ScheduleAnyway "$(jp deploy/even "$c.whenUnsatisfiable}")"
  assert_eq "labelSelector" even "$(jp deploy/even "$c.labelSelector.matchLabels.app}")"
}

ex5() {
  apply 05-pdb.yaml
  wait_rollout deploy/web
  assert_eq "minAvailable" 1 "$(jp pdb/web-pdb '{.spec.minAvailable}')"
  wait_jp pdb/web-pdb '{.status.disruptionsAllowed}' 1 30
}

run_exercise 1 "nodeSelector" ex1
run_exercise 2 "мягкий podAntiAffinity" ex2
run_exercise 3 "toleration" ex3
run_exercise 4 "topologySpreadConstraints" ex4
run_exercise 5 "PodDisruptionBudget" ex5
finish
