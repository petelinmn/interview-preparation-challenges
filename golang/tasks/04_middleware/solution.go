//go:build solution

package middleware

import (
	"context"
	"crypto/subtle"
	"net/http"
	"strings"
)

// ============================================================================
// РЕШЕНИЕ задачи 4. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Порядок: RequestID снаружи (чтобы id был у всех логов), Recover сразу
//     под ним (чтобы паника в auth тоже стала 500), затем авторизация.
//   - Нужны ли метрики и логи (статус, время)? Тогда нужен обёрнутый
//     ResponseWriter, запоминающий статус.
//
// Разбор.
//   - Middleware — функция Handler -> Handler. Chain применяет их с конца, так
//     первый в списке оказывается снаружи и выполняется первым.
//   - Ключ контекста — свой тип: строковые ключи из разных пакетов могли бы
//     совпасть и затереть друг друга.
//   - Recover. recover() работает только внутри defer в той же горутине.
//     Паника в горутине, которую запустил обработчик, этим не ловится и
//     роняет весь процесс.
//   - http.ErrAbortHandler — штатный способ оборвать ответ; net/http сам его
//     обрабатывает без лога, поэтому пробрасываем.
//   - Свой writer запоминает, что заголовок уже отправлен: после этого
//     WriteHeader(500) был бы бесполезен и дал бы предупреждение в логе.
//   - subtle.ConstantTimeCompare: обычное сравнение завершается на первом
//     отличающемся байте, и по времени ответа можно подбирать токен.
//
// Что обычно спрашивают дальше:
//   - Как передать в обработчик пользователя из токена?
//   - Как измерить время запроса и статус ответа (обёртка над ResponseWriter)?
// ============================================================================

type ctxKey struct{}

func Chain(h http.Handler, mws ...Middleware) http.Handler {
	for i := len(mws) - 1; i >= 0; i-- {
		h = mws[i](h)
	}
	return h
}

func RequestIDFrom(r *http.Request) string {
	id, _ := r.Context().Value(ctxKey{}).(string)
	return id
}

func RequestID(newID func() string) Middleware {
	return func(next http.Handler) http.Handler {
		return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			id := r.Header.Get("X-Request-ID")
			if id == "" {
				id = newID()
			}
			w.Header().Set("X-Request-ID", id)
			next.ServeHTTP(w, r.WithContext(context.WithValue(r.Context(), ctxKey{}, id)))
		})
	}
}

type trackingWriter struct {
	http.ResponseWriter
	wrote bool
}

func (w *trackingWriter) WriteHeader(code int) {
	w.wrote = true
	w.ResponseWriter.WriteHeader(code)
}

func (w *trackingWriter) Write(p []byte) (int, error) {
	w.wrote = true
	return w.ResponseWriter.Write(p)
}

func Recover() Middleware {
	return func(next http.Handler) http.Handler {
		return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			tw := &trackingWriter{ResponseWriter: w}
			defer func() {
				rec := recover()
				if rec == nil {
					return
				}
				if rec == http.ErrAbortHandler {
					panic(rec)
				}
				if !tw.wrote {
					http.Error(w, "internal error", http.StatusInternalServerError)
				}
			}()
			next.ServeHTTP(tw, r)
		})
	}
}

func BearerAuth(token string) Middleware {
	want := []byte(token)
	return func(next http.Handler) http.Handler {
		return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			got, ok := strings.CutPrefix(r.Header.Get("Authorization"), "Bearer ")
			if !ok || subtle.ConstantTimeCompare([]byte(got), want) != 1 {
				w.Header().Set("WWW-Authenticate", "Bearer")
				http.Error(w, "unauthorized", http.StatusUnauthorized)
				return
			}
			next.ServeHTTP(w, r)
		})
	}
}
