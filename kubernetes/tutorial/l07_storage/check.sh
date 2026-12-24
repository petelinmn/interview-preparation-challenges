#!/usr/bin/env bash
source "$(dirname "$0")/../lib.sh"

ex1() {
  apply 01-emptydir.yaml
  wait_for pod/cache condition=Ready
  assert_eq "medium" Memory "$(jp pod/cache '{.spec.volumes[0].emptyDir.medium}')"
  assert_eq "sizeLimit" 64Mi "$(jp pod/cache '{.spec.volumes[0].emptyDir.sizeLimit}')"
  k exec cache -- sh -c 'echo ok > /cache/f && cat /cache/f' | grep -q ok || fail "запись в /cache не удалась"
  assert_contains "файловая система /cache" tmpfs "$(k exec cache -- df /cache | tail -1)"
}

ex2() {
  apply 02-pvc.yaml
  wait_for pod/writer condition=Ready 90s
  assert_eq "PVC Bound" Bound "$(jp pvc/data '{.status.phase}')"
  assert_eq "размер" 100Mi "$(jp pvc/data '{.spec.resources.requests.storage}')"
  k exec writer -- sh -c 'echo persisted > /data/file.txt' || fail "не удалось записать в /data"
  k delete pod writer --wait=true >/dev/null
  apply 02-pvc.yaml
  wait_for pod/writer condition=Ready 90s
  assert_eq "данные после пересоздания пода" persisted "$(k exec writer -- cat /data/file.txt)"
}

ex3() {
  apply 03-deploy-pvc.yaml
  wait_rollout deploy/app 90s
  assert_eq "стратегия" Recreate "$(jp deploy/app '{.spec.strategy.type}')"
  assert_eq "PVC" app-data "$(jp deploy/app '{.spec.template.spec.volumes[0].persistentVolumeClaim.claimName}')"
  local pod
  pod="$(k get pod -l app=app -o jsonpath='{.items[0].metadata.name}')"
  k exec "$pod" -- sh -c 'echo x > /var/lib/app/test' || fail "каталог /var/lib/app недоступен для записи"
}

run_exercise 1 "emptyDir в памяти" ex1
run_exercise 2 "PVC и сохранность данных" ex2
run_exercise 3 "Deployment с PVC" ex3
finish
