# Урок 9. Job и CronJob

Время: ~45 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l09`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| консольное приложение, которое выполнило работу и вышло | **Job** |
| Hangfire/Quartz recurring job, Windows Task Scheduler, `cron` | **CronJob** |
| миграции EF Core при выкладке (`dotnet ef database update`) | Job (или init-контейнер) |
| код возврата процесса (`return 1`) | код выхода контейнера: 0 — успех, иначе ошибка |
| `Parallel.ForEach` над очередью работ | `completions` + `parallelism` |
| `BackgroundService` (долгоживущий) | **не** Job: Deployment |

## Главное

**Job** запускает поды **до успешного завершения**. Если под упал, Job создаёт новый (до `backoffLimit` раз, с растущей паузой 10 с, 20 с, 40 с…). `restartPolicy` пода в Job обязан быть `OnFailure` или `Never` (но не `Always`).

```yaml
apiVersion: batch/v1
kind: Job
metadata: {name: migrate}
spec:
  completions: 3          # сколько успешных подов нужно
  parallelism: 2          # сколько одновременно
  backoffLimit: 2         # сколько повторов при ошибках
  activeDeadlineSeconds: 300   # общий потолок времени
  ttlSecondsAfterFinished: 60  # автоудаление после завершения
  template:
    spec:
      restartPolicy: Never
      containers:
        - {name: main, image: busybox:1.37, command: ["sh", "-c", "echo work"]}
```

**`OnFailure` против `Never`:** `OnFailure` перезапускает **тот же** под (контейнер), `Never` создаёт **новый** под при каждой ошибке (удобнее разбирать логи упавших попыток).

**Условия завершения:** Job получает условие `Complete` (достаточно успешных подов) или `Failed` (исчерпан `backoffLimit` или вышел `activeDeadlineSeconds`). Завершённые Job и поды остаются в кластере до удаления: задай `ttlSecondsAfterFinished` или `successfulJobsHistoryLimit` у CronJob.

**CronJob** создаёт Job по расписанию (`минута час день_месяца месяц день_недели`, `*/5 * * * *` = каждые 5 минут). Важные поля:
* `concurrencyPolicy`: `Allow` (по умолчанию), `Forbid` (пропустить запуск, если прошлый не закончился), `Replace`;
* `startingDeadlineSeconds` — насколько запоздалый запуск ещё допустим;
* `successfulJobsHistoryLimit` / `failedJobsHistoryLimit` — сколько завершённых Job хранить;
* `timeZone: Europe/Moscow` — без него расписание считается по времени кластера (обычно UTC);
* `suspend: true` — приостановить расписание.

**Идемпотентность.** Задачу могут запустить дважды (повтор после сбоя, перекрытие запусков): пиши обработчики так, чтобы повторный запуск не вредил (проверка «уже сделано», уникальные ключи). Для .NET-консольного приложения: возвращай ненулевой код при ошибке, ловя исключения в `Main`.

**Запустить вручную:** `kubectl create job manual-run --from=cronjob/<имя>`.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/job.yaml
kubectl -n practice get jobs,pods                      # COMPLETIONS 3/3
kubectl -n practice logs job/batch                     # лог одного из подов
kubectl -n practice describe job batch                 # условия и события
kubectl -n practice create job manual --from=cronjob/tick
kubectl -n practice get cronjob
kubectl delete namespace practice
```

## Упражнения

### 1. Параллельный Job
[exercises/01-job.yaml](exercises/01-job.yaml): Job `batch`: 3 успешных завершения, не более 2 подов одновременно, `backoffLimit: 2`; контейнер печатает `work`.

### 2. Упавший Job
[exercises/02-failing.yaml](exercises/02-failing.yaml): Job `fail`, контейнер которого всегда завершается с кодом 1. Настрой его так, чтобы он помечался как `Failed` в течение ~40 секунд: `backoffLimit: 1`, `restartPolicy: Never`.

### 3. CronJob
[exercises/03-cronjob.yaml](exercises/03-cronjob.yaml): CronJob `tick` по расписанию `*/5 * * * *`, `concurrencyPolicy: Forbid`, `successfulJobsHistoryLimit: 1`, `failedJobsHistoryLimit: 1`.

### 4. Автоудаление
[exercises/04-ttl.yaml](exercises/04-ttl.yaml): Job `temp` исчезает через 5 секунд после завершения (`ttlSecondsAfterFinished`).
