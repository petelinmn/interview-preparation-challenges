//go:build solution

package jsonapi

import (
	"encoding/json"
	"errors"
	"fmt"
	"net/http"
	"strconv"
	"strings"
)

// ============================================================================
// РЕШЕНИЕ задачи 28. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: аутентификация, пагинация, версионирование, формат
// ошибок (RFC 7807), идемпотентность POST.
//
// Разбор.
//   - Go 1.22+: ServeMux понимает «METHOD /path/{param}». Метод и параметры
//     пути — из коробки; на неверный метод мультиплексор сам отвечает 405 с
//     заголовком Allow.
//   - 400 — запрос синтаксически неверен (невалидный JSON, неизвестное поле,
//     плохой id); 422 — запрос корректен, но смысл не принят (пустой title).
//   - http.MaxBytesReader ограничивает тело: иначе клиент мог бы прислать
//     гигабайты. При превышении Decode возвращает *http.MaxBytesError — по нему
//     отдаём 413.
//   - DisallowUnknownFields ловит опечатки клиента («tittle»), которые иначе
//     молча игнорировались бы.
//   - PATCH с указателями: nil означает «поле не передано», а не «false» —
//     иначе нельзя отличить done:false от отсутствия поля.
//   - Пустой список — []; nil-срез сериализуется в null и ломает клиентов.
//   - Паника в обработчике: net/http сам восстановится (закроет соединение),
//     но клиенту лучше отдать 500 с JSON; поэтому middleware recover.
//   - Content-Type выставляем ДО WriteHeader: после неё заголовки уже ушли.
//
// Что обычно спрашивают дальше:
//   - Middleware (логи, авторизация), graceful shutdown, ETag/If-Match.
// ============================================================================

type errorBody struct {
	Error string `json:"error"`
}

func writeJSON(w http.ResponseWriter, status int, v any) {
	w.Header().Set("Content-Type", "application/json; charset=utf-8")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(v)
}

func writeError(w http.ResponseWriter, status int, msg string) {
	writeJSON(w, status, errorBody{Error: msg})
}

const maxBody = 1 << 20

func decode(w http.ResponseWriter, r *http.Request, dst any) bool {
	r.Body = http.MaxBytesReader(w, r.Body, maxBody)
	dec := json.NewDecoder(r.Body)
	dec.DisallowUnknownFields()
	if err := dec.Decode(dst); err != nil {
		var tooBig *http.MaxBytesError
		if errors.As(err, &tooBig) {
			writeError(w, http.StatusRequestEntityTooLarge, "body too large")
		} else {
			writeError(w, http.StatusBadRequest, "invalid json")
		}
		return false
	}
	return true
}

func parseID(w http.ResponseWriter, r *http.Request) (int, bool) {
	id, err := strconv.Atoi(r.PathValue("id"))
	if err != nil || id < 1 {
		writeError(w, http.StatusBadRequest, "invalid id")
		return 0, false
	}
	return id, true
}

func recoverMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		defer func() {
			if rec := recover(); rec != nil {
				_ = fmt.Sprint(rec)
				writeError(w, http.StatusInternalServerError, "internal error")
			}
		}()
		next.ServeHTTP(w, r)
	})
}

func NewServer(store Store) http.Handler {
	mux := http.NewServeMux()

	mux.HandleFunc("POST /tasks", func(w http.ResponseWriter, r *http.Request) {
		var in struct {
			Title string `json:"title"`
		}
		if !decode(w, r, &in) {
			return
		}
		if strings.TrimSpace(in.Title) == "" {
			writeError(w, http.StatusUnprocessableEntity, "title is required")
			return
		}
		task := store.Create(strings.TrimSpace(in.Title))
		w.Header().Set("Location", "/tasks/"+strconv.Itoa(task.ID))
		writeJSON(w, http.StatusCreated, task)
	})

	mux.HandleFunc("GET /tasks", func(w http.ResponseWriter, r *http.Request) {
		filter := r.URL.Query().Get("done")
		if filter != "" && filter != "true" && filter != "false" {
			writeError(w, http.StatusBadRequest, "invalid done")
			return
		}
		out := []Task{}
		for _, t := range store.List() {
			if filter == "" || strconv.FormatBool(t.Done) == filter {
				out = append(out, t)
			}
		}
		writeJSON(w, http.StatusOK, out)
	})

	mux.HandleFunc("GET /tasks/{id}", func(w http.ResponseWriter, r *http.Request) {
		id, ok := parseID(w, r)
		if !ok {
			return
		}
		task, found := store.Get(id)
		if !found {
			writeError(w, http.StatusNotFound, "not found")
			return
		}
		writeJSON(w, http.StatusOK, task)
	})

	mux.HandleFunc("PATCH /tasks/{id}", func(w http.ResponseWriter, r *http.Request) {
		id, ok := parseID(w, r)
		if !ok {
			return
		}
		var in struct {
			Title *string `json:"title"`
			Done  *bool   `json:"done"`
		}
		if !decode(w, r, &in) {
			return
		}
		if in.Title != nil {
			trimmed := strings.TrimSpace(*in.Title)
			if trimmed == "" {
				writeError(w, http.StatusUnprocessableEntity, "title is required")
				return
			}
			in.Title = &trimmed
		}
		task, found := store.Update(id, in.Title, in.Done)
		if !found {
			writeError(w, http.StatusNotFound, "not found")
			return
		}
		writeJSON(w, http.StatusOK, task)
	})

	mux.HandleFunc("DELETE /tasks/{id}", func(w http.ResponseWriter, r *http.Request) {
		id, ok := parseID(w, r)
		if !ok {
			return
		}
		if !store.Delete(id) {
			writeError(w, http.StatusNotFound, "not found")
			return
		}
		w.WriteHeader(http.StatusNoContent)
	})

	return recoverMiddleware(mux)
}
