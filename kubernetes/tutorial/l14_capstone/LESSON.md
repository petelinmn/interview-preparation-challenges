# Урок 14. Итоговый проект: веб-портал в Kubernetes

Время: ~90 минут. Упражнение: [exercises/01-portal.yaml](exercises/01-portal.yaml). Проверка: `./run.sh l14`.

Финальное задание собирает всё изученное в один манифест: ConfigMap, Secret, ServiceAccount, Deployment с пробами и ресурсами, Service, PodDisruptionBudget и CronJob. Это типовой «каркас» для .NET-сервиса (здесь вместо него `nginx:1.29`).

## Что нужно собрать

Все объекты — в одном файле `exercises/01-portal.yaml`, в namespace проверки.

| Объект | Требования |
|---|---|
| **ConfigMap** `portal-html` | ключ `index.html` = `<h1>Orders portal v1</h1>` |
| **Secret** `portal-secret` | `stringData`: `API_KEY=k-12345` |
| **ServiceAccount** `portal` | `automountServiceAccountToken: false` |
| **Deployment** `portal` | 2 реплики, `nginx:1.29`, метка `app=portal`; под работает под ServiceAccount `portal` |
| — стратегия | `RollingUpdate`, `maxUnavailable: 0`, `maxSurge: 1` |
| — конфигурация | `portal-html` смонтирован в `/usr/share/nginx/html`; переменная `API_KEY` из Secret `portal-secret` |
| — пробы | `readinessProbe` и `livenessProbe` (`httpGet /` порт 80) |
| — ресурсы | requests: CPU `50m`, память `32Mi`; limits: память `128Mi` |
| — завершение | `terminationGracePeriodSeconds: 20` |
| **Service** `portal` | `ClusterIP`, порт 80 → 80, выбирает поды `app=portal` |
| **PodDisruptionBudget** `portal-pdb` | `minAvailable: 1` для `app=portal` |
| **CronJob** `portal-cleanup` | расписание `0 * * * *`, `concurrencyPolicy: Forbid`, контейнер `busybox:1.37` печатает `cleanup` |

Проверка запросит страницу через Service, прочитает переменную окружения, убедится в отсутствии токена ServiceAccount, удалит под и снова обратится к Service (вторая реплика должна обслужить запрос).

## Подсказки

* Начни с `kubectl apply -f ... --dry-run=server` (проверка по схеме API без создания).
* Каждый шаг проверяй: `kubectl get all`, `kubectl describe pod`, `kubectl get endpoints portal`.
* Поля, которые не помнишь: `kubectl explain deployment.spec.strategy.rollingUpdate`.
* Если под не готов: порт пробы, смонтированный ConfigMap (он заменяет содержимое `/usr/share/nginx/html`), опечатки в метках.
* Селектор Deployment, метки шаблона, селекторы Service и PDB должны указывать на одни и те же поды.

После выполнения подумай, чего здесь **не хватает** для реальной службы: Ingress/Gateway для входящего трафика, HPA (автомасштабирование), NetworkPolicy, `securityContext` (запуск не от root, `readOnlyRootFilesystem`), мониторинг и логи, образы с фиксированным digest, хранение манифестов в Git (GitOps).
