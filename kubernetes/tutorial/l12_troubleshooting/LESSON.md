# Урок 12. Диагностика: чиним сломанные манифесты

Время: ~60 минут. Упражнения: [exercises/](exercises/). Проверка: `./run.sh l12`.

Урок построен наоборот: в каждом упражнении манифест **уже сломан**. Применяй его, смотри, что происходит, находи причину командами `kubectl` и исправляй файл. Эталоны в `solutions/` смотри в последнюю очередь.

## Алгоритм диагностики

```bash
kubectl get pods -o wide                          # 1. статус и перезапуски
kubectl describe pod <имя>                        # 2. раздел Events: что говорит кластер (образ, планировщик, пробы)
kubectl logs <имя> [-c контейнер] [--previous]    # 3. что говорит приложение (--previous — перед последним падением)
kubectl get events --sort-by=.lastTimestamp       # 4. события namespace по времени
kubectl get endpoints <service>                   # 5. есть ли адреса у Service
kubectl exec -it <имя> -- sh                      # 6. посмотреть изнутри (или kubectl debug)
```

## Статусы и причины

| Статус | Что значит | Где искать |
|---|---|---|
| `Pending` | под не назначен на узел | `describe`: `Insufficient cpu/memory`, не сошлись `nodeSelector`/taints, нет PVC |
| `ContainerCreating` | узел выбран, готовятся образ, тома, сеть | `describe`: монтирование тома, секрет |
| `ImagePullBackOff` / `ErrImagePull` | образ не скачивается | опечатка в имени или теге, приватный реестр без `imagePullSecrets` |
| `CrashLoopBackOff` | контейнер запускается и падает | `logs --previous`, код выхода (`describe`: `Exit Code`) |
| `CreateContainerConfigError` | неверная конфигурация контейнера | нет ConfigMap/Secret или ключа в них |
| `Running`, но `READY 0/1` | не проходит readiness-проба | `describe`: `Readiness probe failed`, неверный порт/путь |
| `OOMKilled` (код 137) | превышен лимит памяти | `describe`: `Last State: Terminated Reason: OOMKilled`, поднять лимит или починить утечку |
| `Terminating` долго | не завершается процесс или финализатор | `terminationGracePeriodSeconds`, финализаторы |
| Service не отвечает | нет Endpoints | селектор, порт, readiness |

Коды выхода: `0` успех, `1` ошибка приложения, `137` убит `SIGKILL` (OOM или превышен `terminationGracePeriodSeconds`), `143` корректное завершение по `SIGTERM`, `126/127` команда не найдена или не исполняется.

**Для .NET-приложений:** смотри логи (`Unhandled exception` при старте — проблема конфигурации или недоступная БД), `ASPNETCORE_URLS`/порт (в образах .NET 8+ порт по умолчанию `8080`, а не `80`), права записи в каталог (образы часто работают не от root), `OOMKilled` при утечке памяти или слишком малом лимите.

## Упражнения

| # | Файл | Симптом |
|---|---|---|
| 1 | [01-image.yaml](exercises/01-image.yaml) | `ImagePullBackOff` |
| 2 | [02-crash.yaml](exercises/02-crash.yaml) | `CrashLoopBackOff` |
| 3 | [03-readiness.yaml](exercises/03-readiness.yaml) | под `Running`, но `READY 0/1`, у Service нет Endpoints |
| 4 | [04-pending.yaml](exercises/04-pending.yaml) | под `Pending` |
| 5 | [05-config.yaml](exercises/05-config.yaml) | `CreateContainerConfigError` |
| 6 | [06-oom.yaml](exercises/06-oom.yaml) | `OOMKilled` |

Цель каждого: все поды `Ready` и (где есть Service) ответ по HTTP.
