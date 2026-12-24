# Урок 5. Пробы и ресурсы

Время: ~60 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l05`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| `app.MapHealthChecks("/healthz/live")` | `livenessProbe` |
| `/healthz/ready` (БД, кэш доступны) | `readinessProbe` |
| долгий прогрев (миграции, кэши) | `startupProbe` |
| `GC` / лимиты памяти процесса | `resources.limits.memory` (GC .NET видит лимит контейнера) |
| `ThreadPool` и CPU | `resources.limits.cpu` (лимит вызывает троттлинг) |
| `OutOfMemoryException` | контейнер убит `OOMKilled` (код 137) |

## Главное

**Три вида проб:**
* **`startupProbe`** — «приложение уже запустилось?». Пока она не прошла, остальные пробы отключены. Для медленного старта: `failureThreshold × periodSeconds` = максимум времени на старт;
* **`readinessProbe`** — «готов ли принимать трафик?». При неудаче под **убирается из Endpoints Service** (но не перезапускается). Именно она делает безопасным плавное обновление Deployment (урок 2);
* **`livenessProbe`** — «жив ли процесс?». При неудаче kubelet **перезапускает контейнер**. Ставь её на лёгкую проверку «процесс не завис», **не** проверяй в ней БД и внешние сервисы (иначе сбой БД перезапустит весь сервис каскадом).

**Способы проверки:** `httpGet` (код 200–399), `tcpSocket`, `exec` (команда с кодом 0), `grpc`. Параметры: `initialDelaySeconds`, `periodSeconds`, `timeoutSeconds`, `failureThreshold`, `successThreshold`.

```yaml
readinessProbe:
  httpGet: {path: /healthz/ready, port: 8080}
  periodSeconds: 5
  failureThreshold: 3
```

**Ресурсы.** `requests` — сколько ресурса **гарантируется** и по чему планировщик выбирает узел; `limits` — потолок.
* **CPU** (в ядрах: `500m` = 0,5 ядра): при превышении лимита процесс **замедляется** (троттлинг);
* **память** (`256Mi`): при превышении лимита контейнер **убивается** (`OOMKilled`).

**Классы качества (QoS)** определяют, кого вытеснят при нехватке ресурсов на узле: `Guaranteed` (у всех контейнеров `requests == limits` и для CPU, и для памяти), `Burstable` (что-то задано, но не равно), `BestEffort` (ничего не задано, вытесняется первым).

**.NET и контейнер.** Среда выполнения .NET учитывает лимит памяти контейнера (куча по умолчанию до 75% лимита; настраивается `DOTNET_GCHeapHardLimitPercent`). Лимит CPU меньше 1 ядра ограничивает число рабочих потоков по умолчанию; задавай `requests.cpu` реальным потреблением, а лимит CPU — осторожно (многие команды вообще не ставят CPU limit, оставляя только request).

**Чего избегать:** проба с тем же эндпоинтом, что и тяжёлый запрос; слишком маленький `timeoutSeconds`; liveness без `startupProbe` для медленного приложения (контейнер убьют, не дав запуститься).

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/probes.yaml
kubectl -n practice describe pod -l app=web          # блок Liveness/Readiness и Events
kubectl -n practice get pods -w                      # следить за READY и RESTARTS
kubectl -n practice get pod <имя> -o jsonpath='{.status.qosClass}'
kubectl top pods                                      # нужен metrics-server (в kind по умолчанию нет)
kubectl delete namespace practice
```

## Упражнения

### 1. Readiness
[exercises/01-readiness.yaml](exercises/01-readiness.yaml): Deployment `web` (2 реплики): `readinessProbe` типа `httpGet` на `/`, порт 80, `initialDelaySeconds: 2`, `periodSeconds: 3`.

### 2. Liveness перезапускает контейнер
[exercises/02-liveness.yaml](exercises/02-liveness.yaml): контейнер создаёт файл `/tmp/healthy`, а через 8 секунд удаляет его. Добавь `livenessProbe` (`exec`: `cat /tmp/healthy`, `periodSeconds: 2`, `failureThreshold: 1`), чтобы кластер перезапустил такой контейнер.

### 3. Классы QoS
[exercises/03-qos.yaml](exercises/03-qos.yaml): три пода: `guaranteed` (CPU `100m`, память `64Mi`, requests = limits), `burstable` (requests CPU `50m`, память `32Mi`; limits CPU `200m`, память `64Mi`) и `besteffort` (без ресурсов).

### 4. Три пробы
[exercises/04-all-probes.yaml](exercises/04-all-probes.yaml): Deployment `app` с `startupProbe` (`httpGet /` порт 80, `periodSeconds: 2`, `failureThreshold: 30`), `readinessProbe` (`httpGet /`, `periodSeconds: 5`) и `livenessProbe` (`httpGet /`, `periodSeconds: 10`).
