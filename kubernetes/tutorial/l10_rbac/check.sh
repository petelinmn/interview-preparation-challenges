#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

can() { # субъект глагол ресурс [-> yes/no]
  kubectl auth can-i "$2" "$3" -n "$NS" --as="system:serviceaccount:$NS:$1" 2>/dev/null
}

ex1() {
  apply 01-role.yaml
  assert_eq "list pods" yes "$(can reader list pods)"
  assert_eq "get pods" yes "$(can reader get pods)"
  assert_eq "watch pods" yes "$(can reader watch pods)"
  assert_eq "delete pods" no "$(can reader delete pods)"
  assert_eq "list secrets" no "$(can reader list secrets)"
  assert_eq "в другом namespace" no "$(kubectl auth can-i list pods -n kube-system --as="system:serviceaccount:$NS:reader" 2>/dev/null)"
}

ex2() {
  apply 02-resource-names.yaml
  assert_eq "get configmap/allowed" yes "$(can cfg-reader get configmap/allowed)"
  assert_eq "get configmap/other" no "$(can cfg-reader get configmap/other)"
  assert_eq "list configmaps" no "$(can cfg-reader list configmaps)"
}

ex3() {
  apply 03-pod-sa.yaml
  wait_for pod/client condition=Ready 60s
  local sa=/var/run/secrets/kubernetes.io/serviceaccount code
  code="$(k exec client -- sh -c "curl -s -o /dev/null -w '%{http_code}' --cacert $sa/ca.crt -H \"Authorization: Bearer \$(cat $sa/token)\" https://kubernetes.default.svc/api/v1/namespaces/$NS/pods")"
  assert_eq "HTTP-код чтения подов через API" 200 "$code"
  code="$(k exec client -- sh -c "curl -s -o /dev/null -w '%{http_code}' --cacert $sa/ca.crt -H \"Authorization: Bearer \$(cat $sa/token)\" https://kubernetes.default.svc/api/v1/namespaces/$NS/secrets")"
  assert_eq "HTTP-код чтения secrets (нет права)" 403 "$code"
}

ex4() {
  apply 04-no-token.yaml
  wait_for pod/no-token condition=Ready
  if k exec no-token -- ls /var/run/secrets/kubernetes.io/serviceaccount >/dev/null 2>&1; then
    fail "токен ServiceAccount смонтирован"
  fi
}

run_exercise 1 "Role и RoleBinding" ex1
run_exercise 2 "resourceNames" ex2
run_exercise 3 "под с ServiceAccount обращается к API" ex3
run_exercise 4 "отключение токена" ex4
finish
