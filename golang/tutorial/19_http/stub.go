//go:build !solution

package httplesson

import (
	"context"
	"net/http"
)

// ============================================================================
// Урок 19: HTTP. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/19_http
//           go test -tags solution ./tutorial/19_http   (против решения)
//
// ============================================================================

// Hello отвечает "Hello, <name>!" на запрос с параметром ?name=<name>;
// без параметра (или с пустым) — "Hello, world!". Content-Type:
// "text/plain; charset=utf-8".
func Hello(w http.ResponseWriter, r *http.Request) {
	panic("not implemented")
}

// NewMux возвращает маршрутизатор:
//
//	GET /hello       -> Hello
//	GET /users/{id}  -> JSON {"id":1,"name":"Ann"} (Content-Type: application/json),
//	                    id не число -> 400 и {"error":"bad id"},
//	                    id нет в users -> 404 и {"error":"not found"}.
//
// Другие методы на этих путях — 405 (даёт сам ServeMux по шаблону с методом).
//
// Подсказка: mux.HandleFunc("GET /users/{id}", ...), r.PathValue("id"),
// strconv.Atoi, json.NewEncoder(w).Encode(...), заголовки до WriteHeader.
func NewMux(users map[int]string) http.Handler {
	panic("not implemented")
}

// Logging вызывает log после каждого запроса строкой "<METHOD> <PATH> <STATUS>",
// например "GET /hello 200". Если обработчик не вызывал WriteHeader,
// статус 200.
//
// Подсказка: обёртка над http.ResponseWriter, запоминающая статус в WriteHeader.
func Logging(next http.Handler, log func(string)) http.Handler {
	panic("not implemented")
}

// GetJSON делает GET на url с контекстом ctx через client и разбирает
// JSON-ответ в out. Статус не 200 — ошибка *StatusError с этим кодом
// (тело не разбирается). Ошибки сети и отмены контекста возвращаются
// как есть (errors.Is(err, context.Canceled) должен работать).
//
// Подсказка: http.NewRequestWithContext, client.Do, defer resp.Body.Close().
func GetJSON(ctx context.Context, client *http.Client, url string, out any) error {
	panic("not implemented")
}
