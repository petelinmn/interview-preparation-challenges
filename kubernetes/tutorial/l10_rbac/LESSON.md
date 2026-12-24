# Урок 10. ServiceAccount и RBAC

Время: ~50 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l10`.

## .NET → Kubernetes

| .NET / безопасность | Kubernetes |
|---|---|
| учётная запись службы (`NT SERVICE\...`, managed identity) | **ServiceAccount** пода |
| роли и политики (`[Authorize(Roles = "...")]`) | **Role** / **ClusterRole** (набор разрешений) |
| назначение роли пользователю | **RoleBinding** / **ClusterRoleBinding** |
| JWT-токен сервиса | токен ServiceAccount, смонтированный в под |
| «принцип наименьших привилегий» | минимальные `verbs` на нужные `resources` |
| проверка прав «могу ли я?» | `kubectl auth can-i <действие> <ресурс>` |

## Главное

**RBAC отвечает на вопрос «кто может делать что с чем».** Три составляющие:
* **субъект** — пользователь, группа или **ServiceAccount** (учётная запись пода внутри namespace);
* **Role** (в namespace) или **ClusterRole** (на весь кластер): список правил `apiGroups` + `resources` + `verbs` (`get`, `list`, `watch`, `create`, `update`, `patch`, `delete`); правила только **разрешают**, запретов нет;
* **RoleBinding** / **ClusterRoleBinding** связывает субъект с ролью. `RoleBinding` действует только в своём namespace (даже на ClusterRole).

```yaml
apiVersion: rbac.authorization.k8s.io/v1
kind: Role
metadata: {name: pod-reader}
rules:
  - apiGroups: [""]            # "" = core-группа (pods, services, configmaps, secrets)
    resources: ["pods"]
    verbs: ["get", "list", "watch"]
---
apiVersion: rbac.authorization.k8s.io/v1
kind: RoleBinding
metadata: {name: read-pods}
subjects:
  - kind: ServiceAccount
    name: reader
roleRef:
  kind: Role
  name: pod-reader
  apiGroup: rbac.authorization.k8s.io
```

**ServiceAccount и токен.** Каждый под работает под ServiceAccount (по умолчанию `default`, у него нет прав). Токен подключается в `/var/run/secrets/kubernetes.io/serviceaccount/` (`token`, `ca.crt`, `namespace`) и нужен только поду, который сам обращается к API (операторы, контроллеры, приложения с обнаружением подов). **Обычному .NET-сервису токен не нужен:** отключи его `automountServiceAccountToken: false` (меньше поверхность атаки). Адрес API внутри пода: `https://kubernetes.default.svc`; готовая библиотека для .NET — `KubernetesClient` (`InClusterConfig`).

**`resourceNames`** ограничивает правило конкретными объектами: «читать только ConfigMap `allowed`».

**Проверка прав:** `kubectl auth can-i list pods --as=system:serviceaccount:<ns>:<sa> -n <ns>`; `kubectl auth can-i --list`. Ошибка `Forbidden` (403) в логах приложения — почти всегда нехватка прав у ServiceAccount.

**Принципы:** давай минимальные verbs; не используй `ClusterRoleBinding` на `cluster-admin` для приложений; отдельный ServiceAccount на приложение; секреты (`secrets`) читать разрешай только тем, кому это действительно нужно (`list` на secrets раскрывает все значения).

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/rbac.yaml
kubectl -n practice auth can-i list pods   --as=system:serviceaccount:practice:reader   # yes
kubectl -n practice auth can-i delete pods --as=system:serviceaccount:practice:reader   # no
kubectl -n practice auth can-i --list --as=system:serviceaccount:practice:reader
kubectl -n practice get rolebinding,role,sa
kubectl delete namespace practice
```

## Упражнения

### 1. Роль «читает поды»
[exercises/01-role.yaml](exercises/01-role.yaml): ServiceAccount `reader`, Role `pod-reader` (`get`, `list`, `watch` на `pods`) и RoleBinding `read-pods`, связывающий их.

### 2. Доступ к одному объекту
[exercises/02-resource-names.yaml](exercises/02-resource-names.yaml): ServiceAccount `cfg-reader` может выполнять `get` только для ConfigMap `allowed` (через `resourceNames`).

### 3. Под обращается к API
[exercises/03-pod-sa.yaml](exercises/03-pod-sa.yaml): ServiceAccount, Role и RoleBinding готовы. Укажи поду `client` нужный ServiceAccount, чтобы его токен позволял читать поды через API.

### 4. Без токена
[exercises/04-no-token.yaml](exercises/04-no-token.yaml): Pod `no-token` не должен получать токен ServiceAccount (каталога `/var/run/secrets/kubernetes.io/serviceaccount` в контейнере нет).
