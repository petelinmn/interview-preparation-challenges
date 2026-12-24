# Урок 22. Мини-проект: сервис TODO

Время: 1,5–2 часа. Это финальное задание: оно собирает вместе структуры, карты, ошибки, мьютексы, JSON и HTTP из предыдущих уроков. Если справишься сам, считай, что можешь писать на Go рабочий код.

## Что делает сервис

In-memory REST API списка дел. Хранилище `Store` (карта под мьютексом) и HTTP-обработчик над ним.

| Метод и путь | Тело запроса | Ответ |
|---|---|---|
| `POST /todos` | `{"title":"купить хлеб"}` | `201` и созданная задача |
| `GET /todos` | | `200` и JSON-массив задач по возрастанию `id` (пустой список — `[]`, не `null`) |
| `GET /todos/{id}` | | `200` и задача |
| `PATCH /todos/{id}` | `{"done":true}` | `200` и обновлённая задача |
| `DELETE /todos/{id}` | | `204` без тела |

Задача в JSON: `{"id":1,"title":"купить хлеб","done":false}`.

Ошибки всегда JSON вида `{"error":"<сообщение>"}` с `Content-Type: application/json`:

| Ситуация | Код | Сообщение |
|---|---|---|
| тело не JSON или с неизвестными полями | 400 | `invalid json` |
| `POST` с пустым заголовком (после обрезки пробелов) | 400 | `title is required` |
| `PATCH` без поля `done` | 400 | `done is required` |
| `{id}` не число | 400 | `bad id` |
| задачи с таким `id` нет | 404 | `not found` |

`id` выдаёт хранилище: 1, 2, 3, ... (удалённые не переиспользуются).

## План работы

1. Реализуй `Store` в [stub.go](stub.go): `Add`, `Get`, `List`, `SetDone`, `Delete`. Тесты `TestStore*` проверят логику и безопасность при параллельных вызовах.
2. Реализуй `NewHandler`: используй `http.ServeMux` с шаблонами из урока 19 и `encoding/json`.
3. Прогони `go test ./tutorial/22_capstone`. Затем запусти настоящий сервер и пощупай `curl`'ом (подсказка ниже).
4. Задание «со звёздочкой»: добавь `Logging` из урока 19, `GET /todos?done=true` с фильтром, сохранение в файл JSON при каждом изменении.

## Запуск вручную

Добавь файл `cmd/todo/main.go` (в этом репозитории его нет, он нужен только тебе):

```go
package main

import (
    "log"
    "net/http"

    todo "interviewprep/tutorial/22_capstone"
)

func main() {
    store := todo.NewStore()
    log.Println("listening on :8080")
    log.Fatal(http.ListenAndServe(":8080", todo.NewHandler(store)))
}
```

Запуск с решением: `go run -tags solution ./cmd/todo`. Проверка:

```bash
curl -i -X POST localhost:8080/todos -d '{"title":"buy bread"}'
curl -i localhost:8080/todos
curl -i -X PATCH localhost:8080/todos/1 -d '{"done":true}'
curl -i -X DELETE localhost:8080/todos/1
```
