# Урок 3. Service и DNS

Время: ~60 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l03`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| `HttpClient.BaseAddress = "http://orders"` | DNS-имя **Service** `orders` |
| балансировщик перед группой серверов | Service распределяет трафик по подам |
| `Dns.GetHostAddresses` | DNS кластера: `<service>.<namespace>.svc.cluster.local` |
| статический IP сервера | `ClusterIP` — стабильный виртуальный адрес Service |
| `IHttpClientFactory` + Polly | клиентские повторы поверх Service (Service сам не «умеет» повторять) |
| `launchSettings.json` порт для локальной разработки | `kubectl port-forward` |

## Главное

**Поды смертны, их IP меняются.** Service даёт стабильное имя и IP и выбирает подходящие поды по **селектору меток**. Список реальных адресов подов ведёт объект **Endpoints/EndpointSlice**; в него попадают только поды в состоянии `Ready` (урок 5).

```yaml
apiVersion: v1
kind: Service
metadata:
  name: web
spec:
  selector:
    app: web          # какие поды обслуживать
  ports:
    - port: 80        # порт самого Service
      targetPort: 80  # порт контейнера (число или ИМЯ порта)
```

**Типы Service:**
* `ClusterIP` (по умолчанию) — только внутри кластера;
* `NodePort` — дополнительно открывает порт (30000–32767) на каждом узле;
* `LoadBalancer` — запрашивает внешний балансировщик у облака (в kind без доп. компонентов не получает адрес);
* `ExternalName` — DNS-псевдоним на внешнее имя;
* **headless** (`clusterIP: None`) — без виртуального IP, DNS возвращает адреса самих подов (нужен StatefulSet, урок 8).

**DNS.** Из пода в том же namespace доступно короткое имя: `http://web`; из другого — `web.<namespace>` или полное `web.<namespace>.svc.cluster.local`. Переменные окружения `WEB_SERVICE_HOST` — устаревший способ; используй DNS.

**Именованные порты.** В поде порту можно дать имя (`ports: [{name: http, containerPort: 8080}]`), а в Service ссылаться на него (`targetPort: http`): номер порта потом можно менять только в Deployment.

**Типичная ошибка: у Service нет Endpoints.** Причины: селектор не совпадает с метками подов (опечатка), поды не `Ready`, неверный `targetPort`. Диагностика: `kubectl get endpoints web`, `kubectl describe svc web`, `kubectl get pods --show-labels`.

**Ingress/Gateway** публикуют HTTP-сервисы наружу по доменам и путям; требуют контроллера (в учебном kind его нет), поэтому здесь только `port-forward`.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/app.yaml
kubectl -n practice get svc,endpoints
kubectl -n practice run curl --rm -it --image=busybox:1.37 --restart=Never -- wget -qO- http://web   # запрос из кластера
kubectl -n practice port-forward svc/web 8080:80                                                      # с локальной машины
kubectl -n practice get pods --show-labels
kubectl delete namespace practice
```

## Упражнения

### 1. ClusterIP
[exercises/01-clusterip.yaml](exercises/01-clusterip.yaml): напиши Service `web` для готового Deployment: порт 80, выбор подов по `app=web`.

### 2. Именованный порт
[exercises/02-named-port.yaml](exercises/02-named-port.yaml): Service `api` на порту 8080, который направляет трафик на порт контейнера по **имени** `http`.

### 3. Headless
[exercises/03-headless.yaml](exercises/03-headless.yaml): headless Service `db` (без виртуального IP) для двух подов; DNS-имя должно возвращать адреса обоих подов.

### 4. Чиним селектор
[exercises/04-fix-selector.yaml](exercises/04-fix-selector.yaml): Service создан, но запросы не проходят. Найди причину в манифесте и исправь.

### 5. NodePort
[exercises/05-nodeport.yaml](exercises/05-nodeport.yaml): сделай Service `web-np` типа `NodePort` (порт 80, номер NodePort назначит кластер).
