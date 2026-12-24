//go:build !solution

package jsonapi

import "net/http"

// ============================================================================
// Задача 28: JSON API на net/http — маршрутизация и ошибки
// ============================================================================
//
// Контекст. Небольшой сервис задач (todo) без сторонних фреймворков: Go 1.22+
// умеет методы и параметры пути в http.ServeMux.
//
// Требования (NewServer(store Store) http.Handler):
//  1. POST   /tasks        — тело {"title":"..."}; 201 Created, тело — задача
//     {"id":1,"title":"...","done":false}, заголовок Location: /tasks/1.
//     Пустой или пробельный title -> 422 и {"error":"title is required"};
//     некорректный JSON или лишние поля (DisallowUnknownFields) -> 400
//     {"error":"invalid json"}; тело больше 1 МБ -> 413.
//  2. GET    /tasks        — 200, массив задач по возрастанию id (пустой —
//     [], не null). Фильтр ?done=true|false (иначе 400 {"error":"invalid done"}).
//  3. GET    /tasks/{id}   — 200 или 404 {"error":"not found"}; нечисловой id ->
//     400 {"error":"invalid id"}.
//  4. PATCH  /tasks/{id}   — тело {"title":"...","done":true} — любое из полей
//     необязательно (nil-указатели); 200 с обновлённой задачей, 404, 400, 422
//     как выше.
//  5. DELETE /tasks/{id}   — 204 без тела или 404.
//  6. Неподдерживаемый метод на существующем пути -> 405 с заголовком Allow
//     (это даёт ServeMux с шаблонами "METHOD /path"; убедись, что JSON-тело
//     ошибки не требуется для 405 ServeMux).
//  7. Все ответы с телом — Content-Type: application/json; charset=utf-8.
//  8. Паника в обработчике -> 500 {"error":"internal error"}, сервер живёт.
//  9. Store — интерфейс (ниже в types.go); сервер НЕ владеет данными и
//     реализуется поверх него. Для тестов есть MemStore.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Аутентификация? Пагинация? Версия
//      API? Идемпотентность POST?)
//   - 400 против 422: синтаксическая и семантическая ошибки.
//   - Почему http.MaxBytesReader, а не io.ReadAll без лимита?
//   - Как тестировать обработчики через httptest.NewRecorder без сети?
//
// Проверка:  go test ./tasks/28_jsonapi
//            go test -tags solution ./tasks/28_jsonapi   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. mux.HandleFunc("GET /tasks/{id}", ...) и r.PathValue("id").
//  2. json.NewDecoder(r.Body) + dec.DisallowUnknownFields().
//  3. Общая функция writeJSON(w, status, v) и обёртка recoverMiddleware.
// ============================================================================

func NewServer(store Store) http.Handler {
	panic("not implemented")
}
