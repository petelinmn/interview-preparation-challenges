# Урок 8. StatefulSet и Downward API

Время: ~50 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l08`.

## .NET → Kubernetes

| .NET / эксплуатация | Kubernetes |
|---|---|
| кластер БД/очередей с постоянными именами узлов (`db-1`, `db-2`) | **StatefulSet** |
| «у каждого узла свой диск» | `volumeClaimTemplates` |
| `Environment.MachineName` | имя пода (`HOSTNAME`), Downward API |
| инстанс знает своё имя и IP | `env.valueFrom.fieldRef` |
| `Parallel`/`Sequential` старт узлов | `podManagementPolicy` |

## Главное

**Deployment для stateless, StatefulSet для stateful.** У StatefulSet каждый под имеет:
* **стабильное имя** с порядковым номером: `web-0`, `web-1`, `web-2` (при пересоздании имя то же);
* **стабильное DNS-имя** через headless Service: `web-0.web.<namespace>.svc` (поле `serviceName` обязательно);
* **собственный PVC** из `volumeClaimTemplates` (`www-web-0`, `www-web-1`): после пересоздания пода он подключается к тому же диску;
* **порядок**: по умолчанию поды создаются по очереди (`web-0` должен стать Ready, затем `web-1`), удаляются в обратном порядке.

```yaml
apiVersion: apps/v1
kind: StatefulSet
metadata: {name: web}
spec:
  serviceName: web            # имя headless Service
  replicas: 2
  selector: {matchLabels: {app: web}}
  template: {...}
  volumeClaimTemplates:
    - metadata: {name: www}
      spec:
        accessModes: [ReadWriteOnce]
        resources: {requests: {storage: 50Mi}}
```

**Диски не удаляются автоматически.** Масштабирование вниз и даже удаление StatefulSet оставляют PVC (защита данных). Управляется полем `persistentVolumeClaimRetentionPolicy`. Удалить вручную: `kubectl delete pvc -l app=web`.

**`podManagementPolicy: Parallel`** запускает все поды сразу (порядок не важен); `updateStrategy.rollingUpdate.partition: N` обновляет только поды с номером >= N (поэтапное обновление, «канарейка»).

**Когда нужен StatefulSet:** базы данных, брокеры (Kafka, RabbitMQ), Elasticsearch, ZooKeeper — но на практике БД лучше запускать через **оператор** или брать управляемый сервис. Обычное .NET-приложение почти всегда stateless (Deployment): состояние держат в БД, кэше, очереди.

**Downward API** отдаёт поду информацию о нём самом через переменные или файлы: `metadata.name`, `metadata.namespace`, `status.podIP`, `spec.nodeName`, метки, аннотации, `limits.cpu`/`requests.memory` (через `resourceFieldRef`).

```yaml
env:
  - name: POD_NAME
    valueFrom:
      fieldRef: {fieldPath: metadata.name}
```

В .NET это удобно для логов (`pod_name` в структурных логах), идентификатора инстанса и расчёта размера пула потоков по лимитам.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/sts.yaml
kubectl -n practice get pods -w                         # поды появляются по очереди
kubectl -n practice get pvc                              # www-web-0, www-web-1
kubectl -n practice exec web-0 -- sh -c 'echo web-0 > /usr/share/nginx/html/index.html'
kubectl -n practice delete pod web-0                     # вернётся с тем же именем и диском
kubectl -n practice run dns --rm -it --image=busybox:1.37 --restart=Never -- nslookup web-0.web.practice.svc.cluster.local   # полное имя: короткое busybox резолвит нестабильно
kubectl -n practice scale sts web --replicas=1           # web-1 удалён, но PVC www-web-1 остался
kubectl delete namespace practice
```

## Упражнения

### 1. Headless Service и StatefulSet
[exercises/01-statefulset.yaml](exercises/01-statefulset.yaml): headless Service `web` и StatefulSet `web` (2 реплики, `nginx:1.29`) с `volumeClaimTemplates` `www` (`50Mi`) в `/usr/share/nginx/html`.

### 2. Параллельный запуск и поэтапное обновление
[exercises/02-parallel.yaml](exercises/02-parallel.yaml): StatefulSet `par` (3 реплики): поды запускаются параллельно, обновление RollingUpdate с `partition: 1`.

### 3. Downward API
[exercises/03-downward.yaml](exercises/03-downward.yaml): StatefulSet `id` (2 реплики, `busybox:1.37`): переменная `POD_NAME` — имя пода, `POD_IP` — IP пода (через `fieldRef`).
