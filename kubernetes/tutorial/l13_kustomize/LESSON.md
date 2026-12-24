# Урок 13. Kustomize: один манифест — много окружений

Время: ~45 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l13`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| `appsettings.json` + `appsettings.Production.json` (наложение настроек) | **Kustomize**: `base` + `overlays/prod` |
| трансформации `web.config` / `Web.Release.config` | патчи Kustomize |
| NuGet-пакет с параметрами | **Helm-чарт** (шаблоны + `values.yaml`) |
| `dotnet publish -c Release` под окружение | сборка итоговых манифестов `kubectl kustomize` |
| CI/CD с подстановкой версии образа | `images:` в kustomization (`newTag`) |

## Главное

**Проблема:** манифесты для dev, test и prod почти одинаковы, но различаются именами, числом реплик, образами, конфигурацией. Копировать файлы — значит расходиться. **Kustomize** (встроен в `kubectl`) хранит общую часть (`base`) и **накладывает** изменения (`overlay`) без шаблонов: исходные YAML остаются валидными манифестами.

```text
app/
  base/
    deployment.yaml
    service.yaml
    kustomization.yaml        # resources: [deployment.yaml, service.yaml]
  overlays/
    prod/
      kustomization.yaml      # resources: [../../base] + изменения
```

**Что умеет `kustomization.yaml`:**
* `resources` — какие файлы или каталоги включить (в overlay: `../base`);
* `namePrefix` / `nameSuffix`, `namespace` — переименовать объекты и поместить в namespace (ссылки между объектами обновляются);
* `labels` (с `includeSelectors: true` — также в селекторы) и `commonAnnotations`;
* `images` — заменить образ или тег (`name: nginx`, `newTag: "1.29"`) без правки Deployment;
* `replicas` — число реплик по имени Deployment;
* `configMapGenerator`, `secretGenerator` — создают ConfigMap/Secret из литералов и файлов; к имени добавляется **хеш** содержимого, а все ссылки обновляются: изменение конфигурации меняет шаблон пода и запускает перекатку (решает проблему «ConfigMap изменился, а поды не перезапустились»);
* `patches` — точечные изменения: *strategic merge* (фрагмент YAML, сливаемый с объектом) или *JSON 6902* (операции `add`/`replace`/`remove` по пути).

```yaml
# overlays/prod/kustomization.yaml
resources: [../../base]
namePrefix: prod-
replicas:
  - {name: web, count: 3}
images:
  - {name: nginx, newTag: "1.29"}
patches:
  - target: {kind: Deployment, name: web}
    patch: |-
      - op: add
        path: /spec/template/spec/containers/0/env
        value: [{name: ASPNETCORE_ENVIRONMENT, value: Production}]
```

**Команды:** `kubectl kustomize overlays/prod` (показать результат), `kubectl apply -k overlays/prod`, `kubectl diff -k overlays/prod` (что изменится), `kubectl delete -k ...`. Всегда смотри результат `kubectl kustomize` перед применением.

**Helm** — другой подход: чарт (шаблоны Go), параметры в `values.yaml`, релизы с историей (`helm install`, `helm upgrade`, `helm rollback`). Подходит для сторонних приложений (Ingress-контроллеры, базы, мониторинг); для собственных сервисов часто достаточно Kustomize. В этом учебнике Helm не запускается (не входит в `kubectl`).

**GitOps.** Манифесты и overlays лежат в Git, а Argo CD или Flux постоянно приводят кластер к состоянию из репозитория; деплой = merge в ветку.

## Команды для практики

```bash
kubectl kustomize demo/overlay                 # показать итоговый YAML, ничего не создавая
kubectl create namespace practice
kubectl -n practice apply -k demo/overlay
kubectl -n practice get deploy,svc,cm
kubectl -n practice delete -k demo/overlay
kubectl delete namespace practice
```

## Упражнения

В каждом упражнении `base`/исходные файлы готовы, нужно дописать `kustomization.yaml`.

### 1. Overlay для prod
[exercises/01-overlay/prod/kustomization.yaml](exercises/01-overlay/prod/kustomization.yaml): подключи `../base`; префикс имён `prod-`; метка `env=prod` (в том числе в селекторах); 3 реплики Deployment `web`; образ `nginx` версии `1.29`.

### 2. Генераторы
[exercises/02-generators/kustomization.yaml](exercises/02-generators/kustomization.yaml): добавь `configMapGenerator` `app-config` (`LOG_LEVEL=Debug`) и `secretGenerator` `app-secret` (`password=s3cr3t`), на которые ссылается готовый Deployment.

### 3. Патч
[exercises/03-patch/kustomization.yaml](exercises/03-patch/kustomization.yaml): патчем добавь Deployment `api` лимит памяти `128Mi` и запрос `64Mi` для контейнера `api`, а также переменную `ASPNETCORE_ENVIRONMENT=Production`.
