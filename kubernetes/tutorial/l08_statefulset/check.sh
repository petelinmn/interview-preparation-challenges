#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-statefulset.yaml
  wait_rollout sts/web 120s
  assert_eq "clusterIP" None "$(jp svc/web '{.spec.clusterIP}')"
  assert_eq "serviceName" web "$(jp sts/web '{.spec.serviceName}')"
  assert_eq "PVC web-0" Bound "$(jp pvc/www-web-0 '{.status.phase}')"
  assert_eq "PVC web-1" Bound "$(jp pvc/www-web-1 '{.status.phase}')"
  k exec web-0 -- sh -c 'echo from-web-0 > /usr/share/nginx/html/index.html' || fail "не удалось записать в том web-0"
  k delete pod web-0 --wait=true >/dev/null
  wait_for pod/web-0 condition=Ready 90s
  assert_eq "данные пережили пересоздание web-0" from-web-0 "$(k exec web-0 -- cat /usr/share/nginx/html/index.html)"
  assert_contains "DNS web-1.web.$NS.svc.cluster.local" "$(jp pod/web-1 '{.status.podIP}')" "$(dns_lookup "web-1.web.$NS.svc.cluster.local")"
}

ex2() {
  apply 02-parallel.yaml
  wait_rollout sts/par 120s
  assert_eq "podManagementPolicy" Parallel "$(jp sts/par '{.spec.podManagementPolicy}')"
  assert_eq "partition" 1 "$(jp sts/par '{.spec.updateStrategy.rollingUpdate.partition}')"
  assert_eq "готовых" 3 "$(jp sts/par '{.status.readyReplicas}')"
  # поэтапное обновление: меняем образ, поды с номером < 1 (par-0) не должны обновиться
  k set image sts/par main=nginx:1.28 >/dev/null
  sleep 15
  assert_eq "par-0 не обновлён" nginx:1.29 "$(jp pod/par-0 '{.spec.containers[0].image}')"
  assert_eq "par-1 обновлён" nginx:1.28 "$(jp pod/par-1 '{.spec.containers[0].image}')"
}

ex3() {
  apply 03-downward.yaml
  wait_rollout sts/id 90s
  assert_eq "POD_NAME в id-0" id-0 "$(k exec id-0 -- printenv POD_NAME)"
  assert_eq "POD_NAME в id-1" id-1 "$(k exec id-1 -- printenv POD_NAME)"
  assert_eq "POD_IP" "$(jp pod/id-1 '{.status.podIP}')" "$(k exec id-1 -- printenv POD_IP)"
}

run_exercise 1 "StatefulSet, headless Service, тома" ex1
run_exercise 2 "Parallel и partition" ex2
run_exercise 3 "Downward API" ex3
finish
