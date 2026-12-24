# Урок 7. Тома и постоянное хранилище

Время: ~60 минут. Примеры: [demo/](demo/). Упражнения: [exercises/](exercises/). Проверка: `./run.sh l07`.

## .NET → Kubernetes

| .NET | Kubernetes |
|---|---|
| временные файлы (`Path.GetTempPath()`) | `emptyDir` (живёт, пока жив под) |
| каталог данных на диске сервера (загрузки, SQLite, ключи Data Protection) | **PersistentVolumeClaim** (PVC) |
| «диск, подключаемый к VM» | PersistentVolume (PV), выданный `StorageClass` |
| общий сетевой диск (SMB/NFS) | том с `ReadWriteMany` (нужна поддержка хранилища) |
| `appsettings.json` рядом с приложением | ConfigMap-том (урок 4) |
| логи в файл `logs/app.log` | **логи в stdout** (`kubectl logs`), а не в файлы |

## Главное

**Файловая система контейнера эфемерна.** Всё, что записано в слой контейнера, исчезает при перезапуске; кроме того, у пода может быть несколько реплик на разных узлах. Данные, которые должны пережить под, хранят в **томах**.

**Виды томов (самое нужное):**
* `emptyDir` — пустой каталог на узле, создаётся вместе с подом и удаляется с ним; общий для контейнеров пода; `medium: Memory` — в памяти (tmpfs), `sizeLimit` ограничивает размер;
* `configMap`, `secret` — файлы из конфигурации (урок 4);
* `persistentVolumeClaim` — постоянный диск, подключаемый по заявке;
* `hostPath` — каталог узла (опасно, только для системных компонентов).

**PV / PVC / StorageClass.** Приложение подаёт **заявку** (`PersistentVolumeClaim`): сколько места и какой режим доступа. `StorageClass` описывает «как создавать диски» (в облаке: SSD, HDD; в kind: `standard` на локальных каталогах). Динамический провайдер создаёт PV под заявку и связывает их (`Bound`). Режим `volumeBindingMode: WaitForFirstConsumer` откладывает создание диска до запуска пода: до тех пор PVC в состоянии `Pending` — это нормально.

```yaml
apiVersion: v1
kind: PersistentVolumeClaim
metadata: {name: data}
spec:
  accessModes: [ReadWriteOnce]
  resources:
    requests: {storage: 100Mi}
# storageClassName не указан — берётся класс по умолчанию
```

**Режимы доступа:** `ReadWriteOnce` (RWO — один узел на запись), `ReadOnlyMany`, `ReadWriteMany` (несколько узлов: NFS, облачные файловые хранилища), `ReadWriteOncePod` (один под). Блочные диски облака почти всегда RWO.

**Политика освобождения** (`reclaimPolicy` класса): `Delete` (диск удаляется вместе с PVC; значение по умолчанию у динамических) или `Retain` (диск остаётся). Для важных данных задай `Retain` и делай резервные копии.

**Deployment + RWO + RollingUpdate = ловушка.** Новый под может оказаться на другом узле и не смонтировать диск, пока старый не освободит его. Для одной реплики с PVC используй `strategy: Recreate`; для нескольких реплик с собственными дисками нужен StatefulSet (урок 8).

**ASP.NET Core:** ключи Data Protection (куки, антифорджери-токены) при нескольких репликах нужно хранить в общем месте (том, БД, Redis), иначе после перезапуска или на соседней реплике сессии «слетят». Загрузки пользователей — в объектное хранилище (S3/Blob), а не в локальную папку пода.

**subPath и readOnly.** `subPath` монтирует подкаталог тома; `readOnly: true` в `volumeMounts` защищает данные от записи из контейнера.

## Команды для практики

```bash
kubectl create namespace practice
kubectl -n practice apply -f demo/pvc.yaml
kubectl -n practice get pvc,pv                       # PVC Pending до запуска пода — норма
kubectl -n practice exec writer -- sh -c 'echo hello > /data/file.txt'
kubectl -n practice delete pod writer                # данные остаются в PVC
kubectl -n practice apply -f demo/pvc.yaml           # под создан заново
kubectl -n practice exec writer -- cat /data/file.txt
kubectl get storageclass
kubectl delete namespace practice                    # PVC удалён вместе с namespace
```

## Упражнения

### 1. `emptyDir` в памяти
[exercises/01-emptydir.yaml](exercises/01-emptydir.yaml): Pod `cache` с томом `emptyDir` в памяти (`medium: Memory`) размером до `64Mi`, смонтированным в `/cache`.

### 2. PVC и сохранность данных
[exercises/02-pvc.yaml](exercises/02-pvc.yaml): PVC `data` (`100Mi`, `ReadWriteOnce`) и Pod `writer`, монтирующий его в `/data`. Проверка запишет файл, удалит под, создаст его заново и убедится, что файл на месте.

### 3. Deployment с одной репликой и PVC
[exercises/03-deploy-pvc.yaml](exercises/03-deploy-pvc.yaml): Deployment `app` (1 реплика, `nginx:1.29`) с PVC `app-data` (`50Mi`), смонтированным в `/var/lib/app`. Выбери стратегию обновления, безопасную для тома `ReadWriteOnce`.
