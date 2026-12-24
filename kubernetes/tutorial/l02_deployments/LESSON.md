# Урок 2. Deployment и ReplicaSet

Время: ~60 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l02` (из папки `kubernetes/tutorial`).

## .NET → Kubernetes

| .NET / обычный деплой | Kubernetes |
|---|---|
| «запусти три экземпляра сервиса» | `replicas: 3` в Deployment |
| выкладка новой версии без простоя (blue-green вручную) | `RollingUpdate`: поды заменяются постепенно |
| откат на прошлую версию | `kubectl rollout undo` |
| рестарт упавшего процесса службой Windows | ReplicaSet пересоздаёт под |
| `appsettings`/окружение для сервиса | `env` в шаблоне пода |
| `IHostApplicationLifetime`, graceful shutdown | `SIGTERM` + `terminationGracePeriodSeconds` |

## Главное

**Deployment → ReplicaSet → Pod.** Ты описываешь Deployment (какой образ, сколько копий, как обновлять). Он создаёт **ReplicaSet** (следит за числом подов одной версии шаблона), а тот — сами поды. При смене шаблона (образ, переменные) Deployment создаёт **новый** ReplicaSet и плавно переносит на него поды; старый остаётся с 0 подов для отката.

**Селектор и метки.** `spec.selector.matchLabels` определяет, какие поды принадлежат Deployment, и **обязан совпадать** с метками в `spec.template.metadata.labels`. Селектор нельзя менять после создания.

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: web
spec:
  replicas: 3
  selector:
    matchLabels: {app: web}
  template:
    metadata:
      labels: {app: web}
    spec:
      containers:
        - name: web
          image: nginx:1.28
```

**Стратегии обновления:**
* `RollingUpdate` (по умолчанию): `maxSurge` (сколько подов можно создать сверх `replicas`), `maxUnavailable` (сколько может быть недоступно). Бесшовный вариант: `maxUnavailable: 0, maxSurge: 1` (новый под должен стать готовым, прежде чем старый остановят; это работает только с readiness-пробой, урок 5);
* `Recreate`: сначала останавливает все старые, потом запускает новые (для приложений, которые не могут работать в двух версиях одновременно).

`minReadySeconds` — сколько под должен быть готовым, чтобы считаться доступным; `revisionHistoryLimit` — сколько старых ReplicaSet хранить для отката (по умолчанию 10); `progressDeadlineSeconds` — через сколько секунд застрявшее обновление помечается как неудачное.

**Откат.** `kubectl rollout history deploy/web`, `kubectl rollout undo deploy/web` (на предыдущую версию), `--to-revision=N`. Аннотация `kubernetes.io/change-cause` подписывает ревизию.

**Остановка пода и .NET.** Kubernetes шлёт контейнеру `SIGTERM`, ждёт `terminationGracePeriodSeconds` (30 с по умолчанию), затем `SIGKILL`. ASP.NET Core на `SIGTERM` останавливает хост корректно, дожидаясь запросов (`HostOptions.ShutdownTimeout`); значение должно быть меньше периода ожидания.

**Масштабирование.** `kubectl scale deploy/web --replicas=5`; но источник истины — манифест: ручное изменение исчезнет при следующем `apply`, если `replicas` указан в файле.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/deployment.yaml
kubectl -n practice get deploy,rs,pods                      # цепочка Deployment -> ReplicaSet -> Pod
kubectl -n practice rollout status deploy/web
kubectl -n practice set image deploy/web web=nginx:1.29     # запустить обновление
kubectl -n practice rollout history deploy/web
kubectl -n practice rollout undo deploy/web                 # откат
kubectl -n practice scale deploy/web --replicas=5
kubectl -n practice delete pod -l app=web --wait=false      # удалили поды — ReplicaSet создаст новые
kubectl delete namespace practice
```

## Упражнения

### 1. Deployment на три копии
[exercises/01-web.yaml](exercises/01-web.yaml): Deployment `web`, 3 реплики, `nginx:1.28`, метка `app=web` (в селекторе и шаблоне).

### 2. Плавное обновление
[exercises/02-rolling.yaml](exercises/02-rolling.yaml): Deployment `api`, 3 реплики, `nginx:1.28`; стратегия `RollingUpdate` с `maxSurge: 1`, `maxUnavailable: 0`; `minReadySeconds: 3`; `revisionHistoryLimit: 3`. Проверка обновит образ до `nginx:1.29` и откатит его.

### 3. Deployment для .NET-сервиса
[exercises/03-dotnet.yaml](exercises/03-dotnet.yaml): Deployment `orders` (2 реплики, образ `nginx:1.29` вместо реального сервиса): порт контейнера `8080` с именем `http`, переменные `ASPNETCORE_URLS=http://+:8080` и `ASPNETCORE_ENVIRONMENT=Production`, `terminationGracePeriodSeconds: 20`.

### 4. Стратегия Recreate
[exercises/04-recreate.yaml](exercises/04-recreate.yaml): Deployment `legacy`, 2 реплики, `nginx:1.28`, стратегия `Recreate`.
