#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-readiness.yaml
  wait_rollout deploy/web
  local p='{.spec.template.spec.containers[0].readinessProbe'
  assert_eq "path" / "$(jp deploy/web "$p.httpGet.path}")"
  assert_eq "port" 80 "$(jp deploy/web "$p.httpGet.port}")"
  assert_eq "initialDelaySeconds" 2 "$(jp deploy/web "$p.initialDelaySeconds}")"
  assert_eq "periodSeconds" 3 "$(jp deploy/web "$p.periodSeconds}")"
}

ex2() {
  apply 02-liveness.yaml
  wait_for pod/live condition=Ready 40s
  wait_ge pod/live '{.status.containerStatuses[0].restartCount}' 1 60
}

ex3() {
  apply 03-qos.yaml
  wait_jp pod/guaranteed '{.status.qosClass}' Guaranteed 20
  wait_jp pod/burstable '{.status.qosClass}' Burstable 20
  wait_jp pod/besteffort '{.status.qosClass}' BestEffort 20
  assert_eq "burstable limits.cpu" 200m "$(jp pod/burstable '{.spec.containers[0].resources.limits.cpu}')"
}

ex4() {
  apply 04-all-probes.yaml
  wait_rollout deploy/app
  local c='{.spec.template.spec.containers[0]'
  assert_eq "startup periodSeconds" 2 "$(jp deploy/app "$c.startupProbe.periodSeconds}")"
  assert_eq "startup failureThreshold" 30 "$(jp deploy/app "$c.startupProbe.failureThreshold}")"
  assert_eq "readiness periodSeconds" 5 "$(jp deploy/app "$c.readinessProbe.periodSeconds}")"
  assert_eq "liveness periodSeconds" 10 "$(jp deploy/app "$c.livenessProbe.periodSeconds}")"
}

run_exercise 1 "readinessProbe" ex1
run_exercise 2 "livenessProbe перезапускает контейнер" ex2
run_exercise 3 "классы QoS" ex3
run_exercise 4 "startup, readiness, liveness" ex4
finish
