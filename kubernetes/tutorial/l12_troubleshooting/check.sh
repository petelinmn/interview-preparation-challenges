#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-image.yaml
  wait_rollout deploy/web 60s
  assert_eq "готовых" 1 "$(jp deploy/web '{.status.readyReplicas}')"
}

ex2() {
  apply 02-crash.yaml
  wait_rollout deploy/worker 60s
  sleep 5
  assert_eq "перезапусков" 0 "$(k get pod -l app=worker -o jsonpath='{.items[0].status.containerStatuses[0].restartCount}')"
}

ex3() {
  apply 03-readiness.yaml
  wait_rollout deploy/web 60s
  assert_eq "эндпоинтов" 2 "$(jp endpoints/web '{.subsets[*].addresses[*].ip}' | wc -w | tr -d ' ')"
  assert_contains "ответ через Service" "Welcome to nginx" "$(http_get http://web)"
}

ex4() {
  apply 04-pending.yaml
  wait_rollout deploy/big 60s
}

ex5() {
  apply 05-config.yaml
  wait_for pod/app condition=Ready 40s
  assert_eq "LOG_LEVEL" Debug "$(k exec app -- printenv LOG_LEVEL)"
}

ex6() {
  apply 06-oom.yaml
  wait_for pod/hungry condition=Ready 40s
  sleep 10
  assert_eq "перезапусков" 0 "$(jp pod/hungry '{.status.containerStatuses[0].restartCount}')"
  assert_contains "лог" allocated "$(k logs hungry)"
}

run_exercise 1 "ImagePullBackOff" ex1
run_exercise 2 "CrashLoopBackOff" ex2
run_exercise 3 "не проходит readiness" ex3
run_exercise 4 "Pending" ex4
run_exercise 5 "CreateContainerConfigError" ex5
run_exercise 6 "OOMKilled" ex6
finish
