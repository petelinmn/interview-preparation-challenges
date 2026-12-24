# Урок 1. Кластер, `kubectl` и Pod

Время: ~60 минут. Манифесты-примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l01` (из папки `kubernetes/tutorial`).

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| процесс приложения (`dotnet MyApp.dll`) | контейнер |
| «машина с несколькими связанными процессами» | **Pod** — один или несколько контейнеров с общей сетью и томами |
| Windows-служба / `IHostedService` на сервере | Pod под управлением Deployment |
| сервер / виртуальная машина | **Node** (узел) |
| `dotnet publish` + Dockerfile | образ контейнера в реестре (`registry/app:1.0`) |
| `appsettings.json`, переменные окружения | `env`, ConfigMap, Secret (урок 4) |
| `docker run` | `kubectl run` / манифест Pod |
| `docker logs`, `docker exec` | `kubectl logs`, `kubectl exec` |
| `docker compose up` | `kubectl apply -f` |

## Главное

**Kubernetes — это цикл согласования (reconciliation loop).** Ты не говоришь «запусти три копии», а описываешь **желаемое состояние** («должно быть три копии») в API-сервере. Контроллеры постоянно сравнивают желаемое с фактическим и исправляют разницу. Поэтому манифесты **декларативны**, а команда `kubectl apply` идемпотентна (повторный запуск ничего не ломает).

**Из чего состоит кластер.**
* **Control plane:** `kube-apiserver` (единственная точка входа, всё общение идёт через него), `etcd` (база состояния), `kube-scheduler` (выбирает узел для пода), `kube-controller-manager` (контроллеры Deployment, Job, Node и других).
* **Node:** `kubelet` (запускает контейнеры по заданию API), контейнерный рантайм (`containerd`), `kube-proxy` (сетевые правила Service).

**Любой объект выглядит одинаково:**

```yaml
apiVersion: v1          # группа/версия API
kind: Pod               # тип объекта
metadata:               # имя, namespace, labels, annotations
  name: hello
spec:                   # желаемое состояние (пишешь ты)
  containers: [...]
# status:               # фактическое состояние (пишет кластер, в манифест не включается)
```

**Pod — наименьшая единица развёртывания.** Контейнеры одного пода: общий IP и порты (`localhost` между ними), общие тома, общее время жизни. Паттерн «sidecar» — второй контейнер рядом с основным (логи, прокси, обновление конфигурации). Под **смертен**: его не «чинят», а пересоздают (с другим IP и именем). Поэтому голые поды в бою не используют: их ведут Deployment, StatefulSet, Job (уроки 2, 8, 9).

**Жизненный цикл:** `Pending` (ждёт узла или образа) → `Running` → `Succeeded` / `Failed`. `restartPolicy`: `Always` (по умолчанию), `OnFailure`, `Never`. Контейнер, который завершается, перезапускается (`CrashLoopBackOff` — слишком частые падения).

**Образ.** Тег `latest` и отсутствие тега означают `imagePullPolicy: Always` и непредсказуемые версии: фиксируй тег (`nginx:1.29`). Для .NET: `mcr.microsoft.com/dotnet/aspnet:10.0`; приложение слушает порт из `ASPNETCORE_HTTP_PORTS` (в образах .NET 8+ по умолчанию 8080, не 80).

**`command` и `args`** переопределяют `ENTRYPOINT` и `CMD` образа: `command` = `ENTRYPOINT`, `args` = `CMD`. Контейнер без долгоживущего процесса сразу завершается (для опытов используй `sleep 3600`).

## Команды для практики

```bash
kubectl config get-contexts                  # какой кластер активен (держи учебный!)
kubectl get nodes -o wide                    # узлы
kubectl create namespace practice            # свой namespace, чтобы не мусорить
kubectl -n practice run hello --image=nginx:1.29 --port=80
kubectl -n practice get pods -o wide         # IP и узел пода
kubectl -n practice describe pod hello       # события (Events) — первое, что читают при проблеме
kubectl -n practice logs hello               # логи (-f следить, --previous прошлый запуск)
kubectl -n practice exec -it hello -- sh     # оболочка внутри
kubectl -n practice port-forward pod/hello 8080:80   # доступ с локальной машины: http://localhost:8080
kubectl -n practice get pod hello -o yaml    # объект целиком, вместе со status
kubectl -n practice run x --image=nginx:1.29 --dry-run=client -o yaml   # сгенерировать манифест, не создавая
kubectl explain pod.spec.containers.ports    # встроенная справка по полям
kubectl delete namespace practice            # убрать всё созданное
```

`kubectl apply -f file.yaml` создаёт или обновляет объект из файла; `kubectl delete -f file.yaml` удаляет.

## Упражнения

В каждом упражнении открой файл в `exercises/`, выполни `TODO` и запусти проверку. Эталоны лежат в `solutions/`.

### 1. Первый pod
[exercises/01-hello.yaml](exercises/01-hello.yaml): Pod `hello` с образом `nginx:1.29`, метками `app=hello` и `tier=web`, переменной окружения `GREETING=hi` и открытым портом 80.

### 2. `command` и `args`
[exercises/02-echo.yaml](exercises/02-echo.yaml): Pod `echo` на `busybox:1.37`, который печатает в лог `ready` и затем остаётся жить (`sleep 3600`).

### 3. Sidecar с общим томом
[exercises/03-sidecar.yaml](exercises/03-sidecar.yaml): Pod `with-sidecar` из двух контейнеров. `web` (`nginx:1.29`) отдаёт файлы из `/usr/share/nginx/html`, `writer` (`busybox:1.37`) каждую секунду записывает текущую дату в `/html/index.html`. Общий том — `emptyDir`.

### 4. Одноразовый pod
[exercises/04-once.yaml](exercises/04-once.yaml): Pod `once`, который печатает `done` и завершается успешно **без перезапусков** (фаза `Succeeded`).

Проверка: `./run.sh l01` (все), `./run.sh l01 3` (третье), `SOLUTION=1 ./run.sh l01` (эталоны).
