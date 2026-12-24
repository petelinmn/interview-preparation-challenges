package jsonapi

import (
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

func do(t *testing.T, h http.Handler, method, target, body string) *httptest.ResponseRecorder {
	t.Helper()
	var reader *strings.Reader
	if body != "" {
		reader = strings.NewReader(body)
	} else {
		reader = strings.NewReader("")
	}
	req := httptest.NewRequest(method, target, reader)
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, req)
	return rec
}

func decodeTask(t *testing.T, rec *httptest.ResponseRecorder) Task {
	t.Helper()
	var task Task
	if err := json.Unmarshal(rec.Body.Bytes(), &task); err != nil {
		t.Fatalf("bad json %q: %v", rec.Body.String(), err)
	}
	return task
}

func errText(t *testing.T, rec *httptest.ResponseRecorder) string {
	t.Helper()
	var e struct{ Error string }
	_ = json.Unmarshal(rec.Body.Bytes(), &e)
	return e.Error
}

func TestCreateAndGet(t *testing.T) {
	h := NewServer(NewMemStore())
	rec := do(t, h, "POST", "/tasks", `{"title":"  buy milk "}`)
	if rec.Code != http.StatusCreated {
		t.Fatalf("status = %d", rec.Code)
	}
	if got := rec.Header().Get("Content-Type"); got != "application/json; charset=utf-8" {
		t.Fatalf("content type = %q", got)
	}
	if rec.Header().Get("Location") != "/tasks/1" {
		t.Fatalf("location = %q", rec.Header().Get("Location"))
	}
	if task := decodeTask(t, rec); task != (Task{ID: 1, Title: "buy milk"}) {
		t.Fatalf("task = %+v", task)
	}
	rec = do(t, h, "GET", "/tasks/1", "")
	if rec.Code != 200 || decodeTask(t, rec).Title != "buy milk" {
		t.Fatalf("get: %d %s", rec.Code, rec.Body)
	}
}

func TestCreateValidation(t *testing.T) {
	h := NewServer(NewMemStore())
	cases := []struct {
		body   string
		status int
		msg    string
	}{
		{`{"title":""}`, 422, "title is required"},
		{`{"title":"   "}`, 422, "title is required"},
		{`{}`, 422, "title is required"},
		{`not json`, 400, "invalid json"},
		{``, 400, "invalid json"},
		{`{"title":"x","extra":1}`, 400, "invalid json"},
		{`{"title":5}`, 400, "invalid json"},
	}
	for _, c := range cases {
		rec := do(t, h, "POST", "/tasks", c.body)
		if rec.Code != c.status || errText(t, rec) != c.msg {
			t.Errorf("body %q: got %d %q, want %d %q", c.body, rec.Code, errText(t, rec), c.status, c.msg)
		}
	}
}

func TestBodyLimit(t *testing.T) {
	h := NewServer(NewMemStore())
	big := `{"title":"` + strings.Repeat("a", 2<<20) + `"}`
	if rec := do(t, h, "POST", "/tasks", big); rec.Code != http.StatusRequestEntityTooLarge {
		t.Fatalf("status = %d", rec.Code)
	}
}

func TestListEmptyIsArrayAndSortedAndFiltered(t *testing.T) {
	h := NewServer(NewMemStore())
	if rec := do(t, h, "GET", "/tasks", ""); strings.TrimSpace(rec.Body.String()) != "[]" {
		t.Fatalf("empty list body = %q", rec.Body.String())
	}
	for _, title := range []string{"a", "b", "c"} {
		do(t, h, "POST", "/tasks", `{"title":"`+title+`"}`)
	}
	do(t, h, "PATCH", "/tasks/2", `{"done":true}`)
	var all, done, open []Task
	_ = json.Unmarshal(do(t, h, "GET", "/tasks", "").Body.Bytes(), &all)
	_ = json.Unmarshal(do(t, h, "GET", "/tasks?done=true", "").Body.Bytes(), &done)
	_ = json.Unmarshal(do(t, h, "GET", "/tasks?done=false", "").Body.Bytes(), &open)
	if len(all) != 3 || all[0].ID != 1 || all[2].ID != 3 {
		t.Fatalf("all = %v", all)
	}
	if len(done) != 1 || done[0].Title != "b" || len(open) != 2 {
		t.Fatalf("done = %v open = %v", done, open)
	}
	rec := do(t, h, "GET", "/tasks?done=maybe", "")
	if rec.Code != 400 || errText(t, rec) != "invalid done" {
		t.Fatalf("got %d %q", rec.Code, errText(t, rec))
	}
}

func TestGetErrors(t *testing.T) {
	h := NewServer(NewMemStore())
	if rec := do(t, h, "GET", "/tasks/99", ""); rec.Code != 404 || errText(t, rec) != "not found" {
		t.Fatalf("got %d %q", rec.Code, errText(t, rec))
	}
	for _, id := range []string{"abc", "0", "-1", "1.5"} {
		if rec := do(t, h, "GET", "/tasks/"+id, ""); rec.Code != 400 || errText(t, rec) != "invalid id" {
			t.Errorf("id %q: got %d %q", id, rec.Code, errText(t, rec))
		}
	}
}

func TestPatchUpdatesOnlyGivenFields(t *testing.T) {
	h := NewServer(NewMemStore())
	do(t, h, "POST", "/tasks", `{"title":"old"}`)
	rec := do(t, h, "PATCH", "/tasks/1", `{"done":true}`)
	if task := decodeTask(t, rec); rec.Code != 200 || task.Title != "old" || !task.Done {
		t.Fatalf("got %d %+v", rec.Code, task)
	}
	rec = do(t, h, "PATCH", "/tasks/1", `{"title":" new "}`)
	if task := decodeTask(t, rec); task.Title != "new" || !task.Done {
		t.Fatalf("got %+v", task)
	}
	rec = do(t, h, "PATCH", "/tasks/1", `{"done":false}`)
	if task := decodeTask(t, rec); task.Done {
		t.Fatalf("done:false must be applied: %+v", task)
	}
}

func TestPatchErrors(t *testing.T) {
	h := NewServer(NewMemStore())
	do(t, h, "POST", "/tasks", `{"title":"x"}`)
	if rec := do(t, h, "PATCH", "/tasks/1", `{"title":""}`); rec.Code != 422 {
		t.Fatalf("empty title: %d", rec.Code)
	}
	if rec := do(t, h, "PATCH", "/tasks/1", `{"nope":1}`); rec.Code != 400 {
		t.Fatalf("unknown field: %d", rec.Code)
	}
	if rec := do(t, h, "PATCH", "/tasks/9", `{"done":true}`); rec.Code != 404 {
		t.Fatalf("missing: %d", rec.Code)
	}
	if rec := do(t, h, "PATCH", "/tasks/x", `{"done":true}`); rec.Code != 400 {
		t.Fatalf("bad id: %d", rec.Code)
	}
}

func TestDelete(t *testing.T) {
	h := NewServer(NewMemStore())
	do(t, h, "POST", "/tasks", `{"title":"x"}`)
	rec := do(t, h, "DELETE", "/tasks/1", "")
	if rec.Code != 204 || rec.Body.Len() != 0 {
		t.Fatalf("got %d %q", rec.Code, rec.Body)
	}
	if rec := do(t, h, "DELETE", "/tasks/1", ""); rec.Code != 404 {
		t.Fatalf("second delete: %d", rec.Code)
	}
	if rec := do(t, h, "GET", "/tasks/1", ""); rec.Code != 404 {
		t.Fatalf("get after delete: %d", rec.Code)
	}
}

func TestMethodNotAllowedHasAllow(t *testing.T) {
	h := NewServer(NewMemStore())
	rec := do(t, h, "PUT", "/tasks/1", "")
	if rec.Code != http.StatusMethodNotAllowed || rec.Header().Get("Allow") == "" {
		t.Fatalf("got %d allow=%q", rec.Code, rec.Header().Get("Allow"))
	}
}

type panicStore struct{ *MemStore }

func (panicStore) List() []Task { panic("db is down") }

func TestPanicBecomes500AndServerSurvives(t *testing.T) {
	h := NewServer(panicStore{NewMemStore()})
	rec := do(t, h, "GET", "/tasks", "")
	if rec.Code != 500 || errText(t, rec) != "internal error" {
		t.Fatalf("got %d %q", rec.Code, rec.Body)
	}
	if rec := do(t, h, "POST", "/tasks", `{"title":"still alive"}`); rec.Code != 201 {
		t.Fatalf("server must keep working: %d", rec.Code)
	}
}
