package todo

import (
	"encoding/json"
	"errors"
	"net/http"
	"net/http/httptest"
	"slices"
	"strings"
	"sync"
	"testing"
)

func TestStoreBasics(t *testing.T) {
	s := NewStore()
	a, err := s.Add("  first  ")
	if err != nil || a.ID != 1 || a.Title != "first" || a.Done {
		t.Fatalf("Add = %+v, %v", a, err)
	}
	b, _ := s.Add("second")
	if b.ID != 2 {
		t.Fatalf("second id = %d", b.ID)
	}
	for _, bad := range []string{"", "   ", "\t\n"} {
		if _, err := s.Add(bad); !errors.Is(err, ErrEmptyTitle) {
			t.Fatalf("Add(%q) err = %v", bad, err)
		}
	}

	got, err := s.SetDone(1, true)
	if err != nil || !got.Done {
		t.Fatalf("SetDone = %+v, %v", got, err)
	}
	if got, _ := s.Get(1); !got.Done {
		t.Fatal("Get must see the update")
	}
	if got, _ := s.SetDone(1, false); got.Done {
		t.Fatal("SetDone(false) must clear the flag")
	}

	if err := s.Delete(1); err != nil {
		t.Fatalf("Delete: %v", err)
	}
	if _, err := s.Get(1); !errors.Is(err, ErrNotFound) {
		t.Fatalf("Get after delete: %v", err)
	}
	if err := s.Delete(1); !errors.Is(err, ErrNotFound) {
		t.Fatalf("second Delete: %v", err)
	}
	if _, err := s.SetDone(99, true); !errors.Is(err, ErrNotFound) {
		t.Fatalf("SetDone missing: %v", err)
	}
	c, _ := s.Add("third")
	if c.ID != 3 {
		t.Fatalf("ids must not be reused, got %d", c.ID)
	}
}

func TestStoreListSorted(t *testing.T) {
	s := NewStore()
	if got := s.List(); got == nil || len(got) != 0 {
		t.Fatalf("empty List = %#v, want empty non-nil", got)
	}
	for _, title := range []string{"a", "b", "c", "d", "e", "f", "g", "h"} {
		s.Add(title)
	}
	s.Delete(3)
	var ids []int
	for _, td := range s.List() {
		ids = append(ids, td.ID)
	}
	if !slices.Equal(ids, []int{1, 2, 4, 5, 6, 7, 8}) {
		t.Fatalf("ids = %v, want ascending", ids)
	}
}

func TestStoreConcurrent(t *testing.T) {
	s := NewStore()
	var wg sync.WaitGroup
	ids := make(chan int, 200)
	for i := 0; i < 200; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			td, err := s.Add("x")
			if err != nil {
				t.Error(err)
				return
			}
			ids <- td.ID
			s.List()
		}()
	}
	wg.Wait()
	close(ids)
	seen := map[int]bool{}
	for id := range ids {
		if seen[id] {
			t.Fatalf("duplicate id %d", id)
		}
		seen[id] = true
	}
	if len(seen) != 200 || len(s.List()) != 200 {
		t.Fatalf("got %d unique ids, %d todos; want 200", len(seen), len(s.List()))
	}
}

// call выполняет запрос к обработчику и возвращает ответ.
func call(h http.Handler, method, target, body string) *httptest.ResponseRecorder {
	rec := httptest.NewRecorder()
	var r *http.Request
	if body == "" {
		r = httptest.NewRequest(method, target, nil)
	} else {
		r = httptest.NewRequest(method, target, strings.NewReader(body))
	}
	h.ServeHTTP(rec, r)
	return rec
}

func decodeTodo(t *testing.T, rec *httptest.ResponseRecorder) Todo {
	t.Helper()
	var td Todo
	if err := json.Unmarshal(rec.Body.Bytes(), &td); err != nil {
		t.Fatalf("response is not a Todo: %q (%v)", rec.Body.String(), err)
	}
	return td
}

func assertError(t *testing.T, rec *httptest.ResponseRecorder, code int, msg string) {
	t.Helper()
	var body map[string]string
	if rec.Code != code || json.Unmarshal(rec.Body.Bytes(), &body) != nil || body["error"] != msg {
		t.Fatalf("got %d %q, want %d {error: %q}", rec.Code, rec.Body.String(), code, msg)
	}
	if ct := rec.Header().Get("Content-Type"); ct != "application/json" {
		t.Fatalf("Content-Type = %q", ct)
	}
}

func TestHandlerHappyPath(t *testing.T) {
	h := NewHandler(NewStore())

	rec := call(h, "POST", "/todos", `{"title":"buy bread"}`)
	if rec.Code != http.StatusCreated || rec.Header().Get("Content-Type") != "application/json" {
		t.Fatalf("POST: %d, Content-Type %q", rec.Code, rec.Header().Get("Content-Type"))
	}
	if td := decodeTodo(t, rec); td != (Todo{ID: 1, Title: "buy bread"}) {
		t.Fatalf("created = %+v", td)
	}
	call(h, "POST", "/todos", `{"title":"second"}`)

	rec = call(h, "GET", "/todos", "")
	var list []Todo
	if rec.Code != 200 || json.Unmarshal(rec.Body.Bytes(), &list) != nil || len(list) != 2 || list[0].ID != 1 || list[1].ID != 2 {
		t.Fatalf("GET /todos: %d %s", rec.Code, rec.Body.String())
	}

	rec = call(h, "GET", "/todos/2", "")
	if rec.Code != 200 || decodeTodo(t, rec).Title != "second" {
		t.Fatalf("GET /todos/2: %d %s", rec.Code, rec.Body.String())
	}

	rec = call(h, "PATCH", "/todos/1", `{"done":true}`)
	if rec.Code != 200 || !decodeTodo(t, rec).Done {
		t.Fatalf("PATCH: %d %s", rec.Code, rec.Body.String())
	}
	if td := decodeTodo(t, call(h, "GET", "/todos/1", "")); !td.Done {
		t.Fatal("PATCH must persist")
	}
	if td := decodeTodo(t, call(h, "PATCH", "/todos/1", `{"done":false}`)); td.Done {
		t.Fatal(`{"done":false} must clear the flag`)
	}

	rec = call(h, "DELETE", "/todos/1", "")
	if rec.Code != http.StatusNoContent || rec.Body.Len() != 0 {
		t.Fatalf("DELETE: %d %q", rec.Code, rec.Body.String())
	}
	assertError(t, call(h, "GET", "/todos/1", ""), 404, "not found")
}

func TestHandlerEmptyListIsArray(t *testing.T) {
	rec := call(NewHandler(NewStore()), "GET", "/todos", "")
	if rec.Code != 200 || strings.TrimSpace(rec.Body.String()) != "[]" {
		t.Fatalf("empty list: %d %q, want []", rec.Code, rec.Body.String())
	}
}

func TestHandlerErrors(t *testing.T) {
	h := NewHandler(NewStore())
	call(h, "POST", "/todos", `{"title":"x"}`)

	tests := []struct {
		name         string
		method, path string
		body         string
		code         int
		msg          string
	}{
		{"invalid json", "POST", "/todos", `{"title":`, 400, "invalid json"},
		{"unknown field", "POST", "/todos", `{"title":"x","extra":1}`, 400, "invalid json"},
		{"empty title", "POST", "/todos", `{"title":"   "}`, 400, "title is required"},
		{"missing title", "POST", "/todos", `{}`, 400, "title is required"},
		{"bad id get", "GET", "/todos/abc", "", 400, "bad id"},
		{"bad id patch", "PATCH", "/todos/abc", `{"done":true}`, 400, "bad id"},
		{"bad id delete", "DELETE", "/todos/abc", "", 400, "bad id"},
		{"not found get", "GET", "/todos/99", "", 404, "not found"},
		{"not found patch", "PATCH", "/todos/99", `{"done":true}`, 404, "not found"},
		{"not found delete", "DELETE", "/todos/99", "", 404, "not found"},
		{"patch invalid json", "PATCH", "/todos/1", `nope`, 400, "invalid json"},
		{"patch without done", "PATCH", "/todos/1", `{}`, 400, "done is required"},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			assertError(t, call(h, tt.method, tt.path, tt.body), tt.code, tt.msg)
		})
	}

	if rec := call(h, "PUT", "/todos/1", `{}`); rec.Code != http.StatusMethodNotAllowed {
		t.Fatalf("PUT: %d, want 405", rec.Code)
	}
}
