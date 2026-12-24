#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-env.yaml
  wait_for pod/app condition=Ready
  assert_eq "LOG_LEVEL" Debug "$(k exec app -- printenv LOG_LEVEL)"
  assert_eq "FEATURE_X" true "$(k exec app -- printenv FEATURE_X)"
}

ex2() {
  apply 02-file.yaml
  wait_for pod/site condition=Ready
  assert_eq "содержимое index.html" "Hello from ConfigMap" "$(k exec site -- cat /usr/share/nginx/html/index.html)"
}

ex3() {
  apply 03-secret.yaml
  wait_for pod/app condition=Ready
  assert_eq "пароль в Secret" "s3cr3t" "$(jp secret/db '{.data.password}' | base64 -d)"
  assert_eq "DB_USER" admin "$(k exec app -- printenv DB_USER)"
  assert_eq "строка подключения" "Host=db;User=admin;Password=s3cr3t" "$(k exec app -- printenv ConnectionStrings__Default)"
}

ex4() {
  apply 04-appsettings.yaml
  wait_for pod/app condition=Ready
  assert_contains "содержимое" '"Warning"' "$(k exec app -- cat /app/appsettings.Production.json)"
  assert_eq "файлов в /app" 1 "$(k exec app -- ls -A /app | wc -l | tr -d ' ')"
}

run_exercise 1 "envFrom из ConfigMap" ex1
run_exercise 2 "файл из ConfigMap" ex2
run_exercise 3 "Secret и строка подключения" ex3
run_exercise 4 "appsettings.Production.json через subPath" ex4
finish
