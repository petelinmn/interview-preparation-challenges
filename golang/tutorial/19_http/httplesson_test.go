package httplesson

import (
	"context"
	"encoding/json"
	"errors"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

func do(h http.Handler, method, target string) *httptest.ResponseRecorder {
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, httptest.NewRequest(method, target, nil))
	return rec
}

func TestHello(t *testing.T) {
	for target, want := range map[string]string{
		"/hello":          "Hello, world!",
		"/hello?name=Ann": "Hello, Ann!",
		"/hello?name=":    "Hello, world!",
		"/hello?name=A+B": "Hello, A B!",
	} {
		rec := do(http.HandlerFunc(Hello), "GET", target)
		if rec.Code != 200 || rec.Body.String() != want {
			t.Errorf("%s: %d %q, want 200 %q", target, rec.Code, rec.Body.String(), want)
		}
		if ct := rec.Header().Get("Content-Type"); ct != "text/plain; charset=utf-8" {
			t.Errorf("%s: Content-Type = %q", target, ct)
		}
	}
}

func TestNewMux(t *testing.T) {
	mux := NewMux(map[int]string{1: "Ann", 2: "Bob"})

	rec := do(mux, "GET", "/users/1")
	var got struct {
		ID   int    `json:"id"`
		Name string `json:"name"`
	}
	if rec.Code != 200 || json.Unmarshal(rec.Body.Bytes(), &got) != nil || got.ID != 1 || got.Name != "Ann" {
		t.Fatalf("/users/1: %d %s", rec.Code, rec.Body.String())
	}
	if ct := rec.Header().Get("Content-Type"); ct != "application/json" {
		t.Fatalf("Content-Type = %q", ct)
	}

	for _, tt := range []struct {
		target string
		code   int
		errMsg string
	}{
		{"/users/99", 404, "not found"},
		{"/users/abc", 400, "bad id"},
	} {
		rec := do(mux, "GET", tt.target)
		var body map[string]string
		if rec.Code != tt.code || json.Unmarshal(rec.Body.Bytes(), &body) != nil || body["error"] != tt.errMsg {
			t.Errorf("%s: %d %s, want %d error %q", tt.target, rec.Code, rec.Body.String(), tt.code, tt.errMsg)
		}
		if ct := rec.Header().Get("Content-Type"); ct != "application/json" {
			t.Errorf("%s: Content-Type = %q", tt.target, ct)
		}
	}

	if rec := do(mux, "GET", "/hello?name=Zed"); rec.Body.String() != "Hello, Zed!" {
		t.Errorf("/hello: %q", rec.Body.String())
	}
	if rec := do(mux, "POST", "/users/1"); rec.Code != http.StatusMethodNotAllowed {
		t.Errorf("POST /users/1: %d, want 405", rec.Code)
	}
	if rec := do(mux, "GET", "/nope"); rec.Code != http.StatusNotFound {
		t.Errorf("/nope: %d, want 404", rec.Code)
	}
}

func TestLogging(t *testing.T) {
	var logs []string
	h := Logging(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.URL.Path == "/missing" {
			http.NotFound(w, r)
			return
		}
		w.Write([]byte("ok")) // без WriteHeader: статус 200
	}), func(s string) { logs = append(logs, s) })

	rec1 := do(h, "GET", "/hello")
	rec2 := do(h, "POST", "/missing")
	if rec1.Body.String() != "ok" || rec2.Code != 404 {
		t.Fatalf("middleware must pass the response through: %d %q / %d", rec1.Code, rec1.Body.String(), rec2.Code)
	}
	if strings.Join(logs, "|") != "GET /hello 200|POST /missing 404" {
		t.Fatalf("logs = %q", logs)
	}
}

func TestGetJSON(t *testing.T) {
	srv := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		switch r.URL.Path {
		case "/ok":
			w.Write([]byte(`{"name":"Ann","n":3}`))
		case "/broken":
			w.Write([]byte(`{"name":`))
		default:
			http.Error(w, "nope", http.StatusTeapot)
		}
	}))
	defer srv.Close()

	var out struct {
		Name string
		N    int
	}
	if err := GetJSON(context.Background(), srv.Client(), srv.URL+"/ok", &out); err != nil || out.Name != "Ann" || out.N != 3 {
		t.Fatalf("ok: %+v, %v", out, err)
	}

	err := GetJSON(context.Background(), srv.Client(), srv.URL+"/teapot", &out)
	var se *StatusError
	if !errors.As(err, &se) || se.Code != http.StatusTeapot {
		t.Fatalf("status error: %v", err)
	}

	if err := GetJSON(context.Background(), srv.Client(), srv.URL+"/broken", &out); err == nil {
		t.Fatal("broken JSON must be an error")
	}

	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	if err := GetJSON(ctx, srv.Client(), srv.URL+"/ok", &out); !errors.Is(err, context.Canceled) {
		t.Fatalf("cancelled context: %v", err)
	}
}
