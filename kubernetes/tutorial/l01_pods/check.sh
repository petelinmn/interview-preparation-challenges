#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-hello.yaml
  wait_for pod/hello condition=Ready
  assert_eq "метка app" hello "$(jp pod/hello '{.metadata.labels.app}')"
  assert_eq "метка tier" web "$(jp pod/hello '{.metadata.labels.tier}')"
  assert_eq "порт" 80 "$(jp pod/hello '{.spec.containers[0].ports[0].containerPort}')"
  assert_eq "GREETING внутри контейнера" hi "$(k exec hello -- printenv GREETING)"
}

ex2() {
  apply 02-echo.yaml
  wait_for pod/echo condition=Ready 40s
  assert_contains "лог" ready "$(k logs echo)"
  assert_eq "фаза" Running "$(jp pod/echo '{.status.phase}')"
}

ex3() {
  apply 03-sidecar.yaml
  wait_for pod/with-sidecar condition=Ready
  assert_eq "контейнеров" 2 "$(jp pod/with-sidecar '{.spec.containers[*].name}' | wc -w | tr -d ' ')"
  sleep 2
  assert_not_empty "index.html от writer" "$(k exec with-sidecar -c writer -- wget -qO- -T 3 http://localhost/)"
}

ex4() {
  apply 04-once.yaml
  wait_jp pod/once '{.status.phase}' Succeeded 40
  assert_contains "лог" done "$(k logs once)"
  assert_eq "перезапусков" 0 "$(jp pod/once '{.status.containerStatuses[0].restartCount}')"
}

run_exercise 1 "pod с метками, env и портом" ex1
run_exercise 2 "command и args" ex2
run_exercise 3 "sidecar с общим томом" ex3
run_exercise 4 "одноразовый pod" ex4
finish
