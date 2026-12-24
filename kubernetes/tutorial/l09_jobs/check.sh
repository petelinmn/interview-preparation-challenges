#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-job.yaml
  wait_for job/batch condition=Complete 90s
  assert_eq "успешных" 3 "$(jp job/batch '{.status.succeeded}')"
  assert_eq "completions" 3 "$(jp job/batch '{.spec.completions}')"
  assert_eq "parallelism" 2 "$(jp job/batch '{.spec.parallelism}')"
  assert_eq "backoffLimit" 2 "$(jp job/batch '{.spec.backoffLimit}')"
  assert_contains "лог" work "$(k logs job/batch)"
}

ex2() {
  apply 02-failing.yaml
  assert_eq "backoffLimit" 1 "$(jp job/fail '{.spec.backoffLimit}')"
  wait_jp job/fail '{.status.conditions[?(@.type=="Failed")].status}' True 60
}

ex3() {
  apply 03-cronjob.yaml
  assert_eq "schedule" "*/5 * * * *" "$(jp cronjob/tick '{.spec.schedule}')"
  assert_eq "concurrencyPolicy" Forbid "$(jp cronjob/tick '{.spec.concurrencyPolicy}')"
  assert_eq "successfulJobsHistoryLimit" 1 "$(jp cronjob/tick '{.spec.successfulJobsHistoryLimit}')"
  assert_eq "failedJobsHistoryLimit" 1 "$(jp cronjob/tick '{.spec.failedJobsHistoryLimit}')"
  k create job manual --from=cronjob/tick >/dev/null || fail "не удалось запустить Job из CronJob"
  wait_for job/manual condition=Complete 60s
}

ex4() {
  apply 04-ttl.yaml
  assert_eq "ttlSecondsAfterFinished" 5 "$(jp job/temp '{.spec.ttlSecondsAfterFinished}')"
  wait_jp job/temp '{.status.succeeded}' 1 40
  # через ~5 секунд после завершения Job удаляется контроллером
  local i=0
  while k get job/temp >/dev/null 2>&1; do
    sleep 1
    i=$((i + 1))
    [ "$i" -lt 40 ] || fail "Job не удалён через 40 с после завершения"
  done
}

run_exercise 1 "Job с параллелизмом" ex1
run_exercise 2 "упавший Job" ex2
run_exercise 3 "CronJob" ex3
run_exercise 4 "автоудаление Job" ex4
finish
