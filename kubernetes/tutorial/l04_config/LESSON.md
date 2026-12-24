# Урок 4. ConfigMap и Secret

Время: ~50 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l04`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| `appsettings.json`, `appsettings.Production.json` | ConfigMap, смонтированный файлом |
| переменные окружения (`Logging__LogLevel__Default`) | `env` / `envFrom` из ConfigMap |
| `IConfiguration["ConnectionStrings:Default"]` | переменная `ConnectionStrings__Default` (двойное подчёркивание вместо `:`) |
| User Secrets, Azure Key Vault | Secret (и внешние хранилища: External Secrets, CSI) |
| `IOptionsMonitor<T>` (перечитывание файла) | файл из ConfigMap обновляется сам, переменные — нет |
| образ без секретов, конфигурация снаружи | принцип 12-factor: один образ, разный конфиг |

## Главное

**Конфигурация не запекается в образ.** Один и тот же образ работает в dev, test и prod, а настройки приходят из окружения. ASP.NET Core читает переменные окружения автоматически, а `__` в имени означает вложенность: `ConnectionStrings__Default=...` ≡ `ConnectionStrings:Default`.

**ConfigMap** хранит пары «ключ-значение» или целые файлы (до ~1 МиБ). **Secret** устроен так же, но предназначен для паролей, токенов, сертификатов: значения хранятся в base64 (это **не шифрование**!), доступ ограничивается RBAC (урок 10), в кластере можно включить шифрование etcd. В Git реальные секреты не коммитят.

```yaml
apiVersion: v1
kind: ConfigMap
metadata: {name: app-config}
data:
  LOG_LEVEL: Debug
  appsettings.json: |
    {"Logging": {"LogLevel": {"Default": "Information"}}}
---
apiVersion: v1
kind: Secret
metadata: {name: db}
type: Opaque
stringData:                 # удобная запись: Kubernetes сам закодирует в base64
  password: s3cr3t
```

**Как передать в контейнер:**
* `env` + `valueFrom.configMapKeyRef` / `secretKeyRef` — одна переменная из одного ключа;
* `envFrom` + `configMapRef` / `secretRef` — **все** ключи как переменные;
* `volumes` + `volumeMounts` — ключи становятся файлами в каталоге; `items` выбирает ключи, `subPath` монтирует **один** файл, не затирая каталог;
* значение, собираемое из других переменных: `$(VAR)` (переменные должны быть объявлены **выше** по списку).

**Обновление.** Файлы из ConfigMap/Secret **обновляются на лету** (с задержкой около минуты), кроме монтирования через `subPath`. Переменные окружения не обновляются **никогда**: нужен перезапуск подов (`kubectl rollout restart deploy/app`). Приложение должно уметь перечитывать файл (ASP.NET Core: `reloadOnChange: true`), иначе тоже нужен рестарт.

**Типичные ошибки:** `CreateContainerConfigError` (нет ConfigMap/Secret или ключа: проверь `kubectl describe pod`), секреты в `env` попадают в `kubectl describe` и логи падений, `immutable: true` защищает от случайной правки и разгружает API.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice create configmap app-config --from-literal=LOG_LEVEL=Debug --from-file=demo/appsettings.json
kubectl -n practice create secret generic db --from-literal=password=s3cr3t
kubectl -n practice get secret db -o jsonpath='{.data.password}' | base64 -d      # декодировать
kubectl -n practice apply -f demo/pod.yaml
kubectl -n practice exec demo -- printenv LOG_LEVEL ConnectionStrings__Default
kubectl -n practice exec demo -- cat /app/appsettings.json
kubectl -n practice rollout restart deploy/<имя>                                   # перечитать переменные
kubectl delete namespace practice
```

## Упражнения

### 1. Переменные из ConfigMap
[exercises/01-env.yaml](exercises/01-env.yaml): ConfigMap `app-config` с ключами `LOG_LEVEL=Debug` и `FEATURE_X=true`; Pod `app` получает **все** ключи как переменные окружения.

### 2. Файл из ConfigMap
[exercises/02-file.yaml](exercises/02-file.yaml): ConfigMap `site` с ключом `index.html` (`Hello from ConfigMap`), смонтированный в `/usr/share/nginx/html` пода `site`.

### 3. Secret и строка подключения
[exercises/03-secret.yaml](exercises/03-secret.yaml): Secret `db` (`username=admin`, `password=s3cr3t`, задай через `stringData`) и Pod `app` с переменными `DB_USER`, `DB_PASSWORD` (из Secret) и `ConnectionStrings__Default=Host=db;User=$(DB_USER);Password=$(DB_PASSWORD)`.

### 4. `appsettings.Production.json` одним файлом
[exercises/04-appsettings.yaml](exercises/04-appsettings.yaml): ConfigMap `appsettings` с ключом `appsettings.Production.json`, смонтированный в `/app/appsettings.Production.json` через `subPath` (в `/app` не должно появиться других файлов от ConfigMap).
