# Kubernetes

Практика Kubernetes для разработчика, который знает .NET и контейнеры: [учебник](tutorial/README.md) из 14 уроков с упражнениями, которые проверяются скриптом на локальном кластере (kind, Docker Desktop, minikube).

| Урок | Тема |
|---|---|
| [1](tutorial/l01_pods/LESSON.md) | Pod, sidecar, `restartPolicy` |
| [2](tutorial/l02_deployments/LESSON.md) | Deployment, rolling update, откат |
| [3](tutorial/l03_services/LESSON.md) | Service, DNS, headless |
| [4](tutorial/l04_config/LESSON.md) | ConfigMap и Secret, `appsettings` |
| [5](tutorial/l05_probes/LESSON.md) | пробы, ресурсы, QoS |
| [6](tutorial/l06_namespaces/LESSON.md) | namespace, квоты, метки |
| [7](tutorial/l07_storage/LESSON.md) | тома и PVC |
| [8](tutorial/l08_statefulset/LESSON.md) | StatefulSet |
| [9](tutorial/l09_jobs/LESSON.md) | Job и CronJob |
| [10](tutorial/l10_rbac/LESSON.md) | RBAC и ServiceAccount |
| [11](tutorial/l11_scheduling/LESSON.md) | размещение подов, PDB |
| [12](tutorial/l12_troubleshooting/LESSON.md) | диагностика: 6 сломанных манифестов |
| [13](tutorial/l13_kustomize/LESSON.md) | Kustomize и overlays |
| [14](tutorial/l14_capstone/LESSON.md) | итоговый проект |

Запуск проверок: из `kubernetes/tutorial/` команда `./run.sh l01` (см. [README учебника](tutorial/README.md)).
