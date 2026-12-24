# Учебник Kubernetes для .NET-разработчика

14 коротких уроков: прочитал → применил манифесты → решил мини-упражнения, которые проверяются скриптом. Цель: за 2–3 дня начать уверенно работать с Kubernetes опытному программисту. Ты уже знаешь контейнеры, конфигурацию ASP.NET Core и health checks; здесь разбирается **как это ложится на Kubernetes**: Pod, Deployment, Service, ConfigMap/Secret, пробы, хранилище, RBAC и диагностика.

Не входит: Helm (в уроке 13 только рассказ), Ingress/Gateway API, metrics-server и HPA, NetworkPolicy, операторы и CRD, сборка образов. Все образы публичные (`nginx`, `busybox`, `curlimages/curl`), код на .NET писать не нужно.

## Установка

Нужны Docker, `kubectl` и локальный кластер. Проще всего **kind** (Kubernetes в Docker):

```bash
kind create cluster --name learn      # контекст kind-learn
kubectl config current-context
kubectl get nodes
```

Подойдут также Docker Desktop, minikube, Rancher Desktop и k3d. Проверялось на kind, Kubernetes 1.34, `kubectl` 1.34 (Kustomize встроен в `kubectl`). В Windows запускай скрипты в Git Bash (WSL тоже работает). Для VS Code поставь расширение **Kubernetes**.

> **Безопасность.** Скрипты проверки отказываются работать в контексте, который не похож на локальный (`kind-*`, `docker-desktop`, `minikube`, `rancher-desktop`, `k3d-*`). Обойти можно `TUT_ALLOW_CONTEXT=1`, но делай это только если уверен, что кластер учебный. Проверка создаёт только namespace `tut-*` с меткой `tut.verify=1` (кластерных объектов нет) и удаляет их по окончании.

## Как проходить урок

Каждый урок — папка `lNN_тема/`:

| Файл | Зачем |
|---|---|
| `LESSON.md` | теория: таблица «.NET → Kubernetes», главное, команды для практики |
| `demo/*.yaml` | примеры: применяй, меняй, смотри, что произойдёт |
| `exercises/NN-*.yaml` | **твои задания**: манифест-заготовка с `# TODO` |
| `solutions/NN-*.yaml` | эталон (подглядывай после попытки) |
| `check.sh` | проверка упражнений урока |

1. Прочитай `LESSON.md`, поработай с `demo/` в своём namespace (`kubectl create namespace practice`).
2. Открой `exercises/01-….yaml`, допиши `# TODO`.
3. Проверь: `./run.sh l01` (все упражнения урока) или `./run.sh l01 2` (только второе). Каждое упражнение выполняется в отдельном временном namespace, который затем удаляется.
4. Застрял: `kubectl describe`, `kubectl explain pod.spec.containers`, затем `solutions/`. Проверить эталон: `SOLUTION=1 ./run.sh l01`.

Команды запускай из этой папки (`kubernetes/tutorial/`). Все уроки: `./run.sh all`. Удалить забытые временные namespace: `./run.sh clean`.

## План на три дня

| Блок | Уроки | Примерно |
|---|---|---|
| **День 1. Основы** | | |
| утро | [1 Pod](l01_pods/LESSON.md), [2 Deployment](l02_deployments/LESSON.md), [3 Service и DNS](l03_services/LESSON.md) | 3 ч |
| день | [4 ConfigMap и Secret](l04_config/LESSON.md), [5 пробы и ресурсы](l05_probes/LESSON.md), [6 namespace, квоты](l06_namespaces/LESSON.md) | 3 ч |
| **День 2. Состояние и доступ** | | |
| утро | [7 тома и PVC](l07_storage/LESSON.md), [8 StatefulSet](l08_statefulset/LESSON.md), [9 Job и CronJob](l09_jobs/LESSON.md) | 3 ч |
| день | [10 RBAC и ServiceAccount](l10_rbac/LESSON.md), [11 размещение подов](l11_scheduling/LESSON.md) | 2,5 ч |
| **День 3. Практика** | | |
| утро | [12 диагностика (6 сломанных манифестов)](l12_troubleshooting/LESSON.md), [13 Kustomize](l13_kustomize/LESSON.md) | 2,5 ч |
| день | [14 итоговый проект](l14_capstone/LESSON.md) | 1,5 ч |

## Шпаргалка .NET → Kubernetes

| .NET / Docker | Kubernetes |
|---|---|
| процесс приложения в контейнере | **Pod** (один или несколько контейнеров с общей сетью и томами) |
| экземпляры за балансировщиком, rolling deploy | **Deployment** (ReplicaSet, `RollingUpdate`) |
| адрес и имя сервиса | **Service** + DNS `имя.namespace.svc.cluster.local` |
| `appsettings.json`, переменные окружения | **ConfigMap**, `env`/`envFrom`; `__` вместо `:` в именах |
| User Secrets, Key Vault | **Secret** (base64, не шифрование!) |
| `/health/live`, `/health/ready` | `livenessProbe`, `readinessProbe`, `startupProbe` |
| лимиты памяти, чтение лимитов GC | `resources.requests/limits`, QoS-классы |
| окружения dev/test/prod | **namespace**, `ResourceQuota`, `LimitRange`; Kustomize overlays |
| Windows-служба с диском | **StatefulSet** + `volumeClaimTemplates` |
| задачи по расписанию, Hangfire/Quartz | **Job**, **CronJob** |
| роли и права | **RBAC**: Role, RoleBinding, ServiceAccount |
| `docker logs`, `docker exec` | `kubectl logs`, `kubectl exec` |

## Десять ловушек

1. Метки шаблона, `spec.selector` Deployment и селектор Service должны совпадать; иначе Service «пустой» (`kubectl get endpoints`).
2. `selector` Deployment неизменяем после создания.
3. Тег `latest` и `imagePullPolicy`: фиксируй версию образа.
4. Без `readinessProbe` под получает трафик, пока приложение ещё стартует; убивающая `livenessProbe` с коротким таймаутом вызывает цикл перезапусков (для медленного старта нужна `startupProbe`).
5. Лимит памяти превышен — `OOMKilled` (код 137); без лимита узел может убить любой под. .NET учитывает лимит контейнера при расчёте кучи GC.
6. `Secret` — это base64, а не шифрование; не клади его в Git.
7. Изменение ConfigMap не перезапускает поды; переменные окружения не обновляются вовсе, а смонтированные файлы — с задержкой (но не при `subPath`). Kustomize-генераторы с хешем решают проблему.
8. Монтирование ConfigMap/тома в каталог **скрывает** его прежнее содержимое.
9. Данные `emptyDir` живут столько же, сколько под; для постоянных данных — PVC.
10. `kubectl delete namespace` удаляет всё внутри; проверяй контекст (`kubectl config current-context`) перед опасными командами.

## Диагностика: что делать, если под не работает

```bash
kubectl get pods -o wide
kubectl describe pod <имя>            # раздел Events внизу: чаще всего ответ там
kubectl logs <имя> [-c контейнер] [--previous]
kubectl get events --sort-by=.lastTimestamp
kubectl get endpoints <service>
kubectl exec -it <имя> -- sh
```

Статусы: `Pending` (не размещён: ресурсы, taints, PVC), `ImagePullBackOff` (образ или секрет реестра), `CrashLoopBackOff` (процесс падает: смотри `logs --previous`), `Running`, но не `Ready` (проба), `OOMKilled`, `Error`.
