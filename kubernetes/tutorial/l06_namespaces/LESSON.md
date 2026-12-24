# Урок 6. Namespace, метки, квоты и LimitRange

Время: ~45 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l06`.

## .NET → Kubernetes

| .NET / эксплуатация | Kubernetes |
|---|---|
| окружения dev / test / prod на одном сервере | **Namespace** |
| квоты на ресурсы для команды | `ResourceQuota` |
| значения по умолчанию для лимитов | `LimitRange` |
| теги и группы серверов | **метки (labels)** и селекторы |
| заметки к объекту (владелец, ссылка на wiki) | **аннотации (annotations)** |
| `Dictionary<string,string>` для поиска | метки: `app.kubernetes.io/name=orders` |

## Главное

**Namespace** разделяет кластер на логические области: имена объектов уникальны внутри одного namespace; на namespace навешивают права (RBAC), квоты, сетевые политики. Базовые: `default`, `kube-system` (системные компоненты), `kube-public`, `kube-node-lease`. Не все объекты namespaced: `Node`, `PersistentVolume`, `StorageClass`, `ClusterRole`, сам `Namespace` — общекластерные (`kubectl api-resources --namespaced=false`). Удаление namespace удаляет **всё** внутри. DNS между namespace: `service.namespace`.

**Метки** — пары «ключ-значение» на любых объектах; по ним работают селекторы Service, Deployment, `kubectl get -l`. Рекомендуемые ключи: `app.kubernetes.io/name`, `app.kubernetes.io/version`, `app.kubernetes.io/component`. Селекторы:
* равенство: `-l env=prod`, `-l env!=dev`;
* множества: `-l 'env in (prod,stage)'`, `-l 'tier notin (db)'`, `-l release` (метка есть);
* несколько условий через запятую = И.

**Аннотации** — произвольные метаданные без селекторов (в том числе настройки для контроллеров: Ingress, Prometheus).

**ResourceQuota** ограничивает суммарное потребление в namespace: число объектов (`pods`, `services`, `configmaps`, `count/deployments.apps`) и ресурсы (`requests.cpu`, `limits.memory`). Если квота на CPU/память задана, то **каждый под обязан указывать requests/limits** (или их должен подставить LimitRange).

**LimitRange** задаёт для контейнеров namespace значения по умолчанию (`default` = limits, `defaultRequest` = requests) и границы (`min`, `max`). Запрос за пределами границ отклоняется при создании.

**Контекст kubectl.** `kubectl config set-context --current --namespace=practice` избавляет от `-n`; `kubens`/`kubectx` — удобные утилиты. Всегда проверяй контекст перед `delete`/`apply` (`kubectl config current-context`).

## Команды для практики

```bash
kubectl get ns
kubectl create namespace practice
kubectl -n practice apply -f demo/quota.yaml
kubectl -n practice describe quota                  # использовано / лимит
kubectl -n practice describe limitrange
kubectl get pods -A --show-labels                    # метки у всех подов кластера
kubectl get pods -A -l 'app in (coredns)'            # выбор по метке во всех namespace
kubectl label pod x env=prod --overwrite -n practice # поставить/изменить метку
kubectl annotate pod x owner=team-a -n practice
kubectl delete namespace practice
```

## Упражнения

### 1. Квота на поды
[exercises/01-quota.yaml](exercises/01-quota.yaml): `ResourceQuota` `pods-quota`: не больше 3 подов и 4 ConfigMap в namespace.

### 2. Значения по умолчанию
[exercises/02-limitrange.yaml](exercises/02-limitrange.yaml): `LimitRange` `defaults`: по умолчанию `requests` — CPU `50m`, память `32Mi`; `limits` — CPU `200m`, память `128Mi`; максимум памяти на контейнер `256Mi`.

### 3. Метки и селекторы
[exercises/03-labels.yaml](exercises/03-labels.yaml): три пода: `a` (`env=prod`, `tier=web`), `b` (`env=prod`, `tier=db`), `c` (`env=dev`, `tier=web`). Проверка выберет их разными селекторами.
