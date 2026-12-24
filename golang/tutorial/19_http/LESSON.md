# Урок 19. HTTP: сервер и клиент

Время: ~50 минут. `go test -v -run Example ./tutorial/19_http`, затем [stub.go](stub.go); типы в [types.go](types.go).

## C# → Go

| C# (ASP.NET Core) | Go (`net/http`) |
|---|---|
| контроллер, `[HttpGet("users/{id}")]` | обработчик + маршрут `mux.HandleFunc("GET /users/{id}", h)` |
| `IActionResult`, `Ok(obj)`, `NotFound()` | пишешь сам: `w.WriteHeader(404)`, `json.NewEncoder(w).Encode(v)` |
| `HttpContext.Request.Query["x"]` | `r.URL.Query().Get("x")` |
| `[FromRoute] int id` | `r.PathValue("id")` (строка: разбери сам через `strconv.Atoi`) |
| middleware `app.Use(...)` | функция `func(http.Handler) http.Handler` |
| `HttpClient` | `http.Client` (создавай **один** и переиспользуй; задай `Timeout`) |
| `HttpContext.RequestAborted` | `r.Context()` |
| `WebApplicationFactory` для тестов | `httptest.NewRecorder` / `httptest.NewServer` |

## Главное

**Обработчик — интерфейс `http.Handler`:** один метод `ServeHTTP(w http.ResponseWriter, r *http.Request)`. `http.HandlerFunc` превращает обычную функцию в `Handler`.

**Маршрутизация (Go 1.22+).** `mux := http.NewServeMux()`, шаблоны с методом и параметрами: `"GET /users/{id}"`, `"POST /users"`, `"GET /files/{path...}"`. Несовпадение метода даёт `405` автоматически, неизвестный путь — `404`.

**Порядок записи ответа:** сначала заголовки (`w.Header().Set(...)`), потом `w.WriteHeader(code)`, потом тело. Первый же `Write` отправляет статус `200`, если `WriteHeader` не звали; после этого заголовки поменять нельзя.

**Middleware** оборачивает обработчик:

```go
func Logging(next http.Handler) http.Handler {
    return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
        // до
        next.ServeHTTP(w, r)
        // после
    })
}
```

Чтобы узнать статус ответа, оберни `ResponseWriter` своей структурой, переопределив `WriteHeader`.

**Клиент.** Всегда `http.NewRequestWithContext(ctx, ...)`, всегда `defer resp.Body.Close()`, всегда проверяй `resp.StatusCode` (клиент не считает `404` ошибкой). `http.DefaultClient` без таймаута зависнет навсегда: задавай `&http.Client{Timeout: ...}`.

**Тесты.** `httptest.NewRecorder()` + `handler.ServeHTTP(rec, httptest.NewRequest(...))` — без сети; `httptest.NewServer(handler)` — реальный сервер на свободном порту для проверки клиента.

**Запуск сервера:** `http.ListenAndServe(":8080", handler)`; в продакшене используй `http.Server` с таймаутами и `Shutdown` для плавной остановки (см. задачу `tasks/14_graceful`).

## Упражнения

Типы в [types.go](types.go). Четыре функции в [stub.go](stub.go). Запуск: `go test ./tutorial/19_http`.
