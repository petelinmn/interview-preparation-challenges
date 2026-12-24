# Урок 11. Планирование подов

Время: ~50 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l11`.

В учебном кластере kind обычно один узел, поэтому многое здесь проверяется по полям манифеста; на многоузловом кластере поведение видно наглядно (`kubectl get pods -o wide`).

## .NET → Kubernetes

| .NET / эксплуатация | Kubernetes |
|---|---|
| «деплой на определённые серверы» | `nodeSelector`, `nodeAffinity` |
| «не ставить две реплики на один сервер» | `podAntiAffinity`, `topologySpreadConstraints` |
| выделенные машины (GPU, SSD) | taints на узле + tolerations в поде |
| вывод сервера из эксплуатации | `kubectl cordon` / `drain` |
| «хотя бы одна копия должна работать во время обслуживания» | **PodDisruptionBudget** |

## Главное

**Планировщик (`kube-scheduler`)** для каждого нового пода выбирает узел: сначала **фильтрует** (хватает ли `requests` по CPU/памяти, подходят ли метки и taints), затем **оценивает** подходящие. Если подходящих узлов нет, под остаётся `Pending` (причина в `kubectl describe pod`: `0/3 nodes are available: ...`).

**Способы повлиять:**
* `nodeSelector` — под только на узлы с указанными метками (`kubernetes.io/os: linux`, `disktype: ssd`);
* **`nodeAffinity`** — то же, но выразительнее: `requiredDuringSchedulingIgnoredDuringExecution` (жёстко) и `preferredDuringScheduling...` (мягко, с весом);
* **`podAffinity` / `podAntiAffinity`** — рядом с другими подами или подальше от них (по `topologyKey`, например `kubernetes.io/hostname` — на уровне узла, `topology.kubernetes.io/zone` — зоны);
* **`topologySpreadConstraints`** — равномерное распределение по узлам/зонам с допустимым перекосом `maxSkew`; `whenUnsatisfiable: DoNotSchedule` (жёстко) или `ScheduleAnyway` (мягко). Обычно удобнее anti-affinity;
* **taints и tolerations.** Taint на узле (`dedicated=gpu:NoSchedule`) отталкивает поды, у которых нет соответствующей toleration. Toleration **разрешает**, но не **заставляет** идти на такой узел (для этого нужен ещё nodeSelector/affinity). Эффекты: `NoSchedule`, `PreferNoSchedule`, `NoExecute` (ещё и выгоняет уже работающие поды);
* `priorityClassName` — приоритет поду; при нехватке ресурсов важные поды вытесняют менее важные.

**Мягкие и жёсткие правила.** Жёсткое правило без подходящих узлов оставляет под `Pending` (например, `required` anti-affinity для 3 реплик на 2 узлах). Для высокой доступности в обычных сервисах ставь **мягкие** правила или `topologySpreadConstraints` с `ScheduleAnyway`.

**Обслуживание узла:** `kubectl cordon <узел>` (не назначать новые поды), `kubectl drain <узел> --ignore-daemonsets --delete-emptydir-data` (аккуратно выселить поды). Выселение уважает **PodDisruptionBudget**: «минимум N подов приложения должны быть доступны» (`minAvailable`) или «максимум N могут быть недоступны» (`maxUnavailable`); `kubectl get pdb` показывает, сколько подов можно выселить прямо сейчас (`ALLOWED DISRUPTIONS`).

**DaemonSet** запускает по одному поду на каждом узле (агенты логов, сетевые плагины); **`kubectl get pods -o wide`** показывает, где что запущено.

## Команды для практики

```bash
kubectl get nodes --show-labels
kubectl describe node <имя> | grep -A5 Taints
kubectl create namespace practice
kubectl -n practice apply -f demo/scheduling.yaml
kubectl -n practice get pods -o wide
kubectl -n practice describe pod <имя>        # раздел Events при Pending
kubectl -n practice get pdb
kubectl delete namespace practice
```

## Упражнения

### 1. `nodeSelector`
[exercises/01-node-selector.yaml](exercises/01-node-selector.yaml): Deployment `linux-only` (1 реплика) размещается только на узлах с меткой `kubernetes.io/os=linux`.

### 2. Мягкий anti-affinity
[exercises/02-anti-affinity.yaml](exercises/02-anti-affinity.yaml): Deployment `spread` (2 реплики) с **предпочтительным** (`preferred`, вес 100) `podAntiAffinity` по `kubernetes.io/hostname` для подов `app=spread`. Обе реплики должны запуститься даже на одном узле.

### 3. Toleration
[exercises/03-toleration.yaml](exercises/03-toleration.yaml): Pod `tolerant` допускает taint `dedicated=gpu` с эффектом `NoSchedule` (`operator: Equal`).

### 4. Равномерное распределение
[exercises/04-spread.yaml](exercises/04-spread.yaml): Deployment `even` (3 реплики) с `topologySpreadConstraints`: `maxSkew: 1`, `topologyKey: kubernetes.io/hostname`, `whenUnsatisfiable: ScheduleAnyway`, селектор `app=even`.

### 5. PodDisruptionBudget
[exercises/05-pdb.yaml](exercises/05-pdb.yaml): PDB `web-pdb`: для подов `app=web` всегда должен быть доступен минимум 1 под.
