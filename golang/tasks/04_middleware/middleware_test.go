package middleware

import (
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

func do(h http.Handler, mutate func(*http.Request)) *httptest.ResponseRecorder {
	req := httptest.NewRequest(http.MethodGet, "/x", nil)
	if mutate != nil {
		mutate(req)
	}
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, req)
	return rec
}

func ok(w http.ResponseWriter, r *http.Request) { _, _ = w.Write([]byte("ok")) }

func TestChain_OrderFirstIsOutermost(t *testing.T) {
	var trace []string
	mark := func(name string) Middleware {
		return func(next http.Handler) http.Handler {
			return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
				trace = append(trace, name+":in")
				next.ServeHTTP(w, r)
				trace = append(trace, name+":out")
			})
		}
	}
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		trace = append(trace, "handler")
	}), mark("a"), mark("b"), mark("c"))

	do(h, nil)

	want := "a:in b:in c:in handler c:out b:out a:out"
	if got := strings.Join(trace, " "); got != want {
		t.Fatalf("got %q, want %q", got, want)
	}
}

func TestChain_NoMiddleware(t *testing.T) {
	rec := do(Chain(http.HandlerFunc(ok)), nil)
	if rec.Body.String() != "ok" {
		t.Fatalf("body = %q", rec.Body.String())
	}
}

func TestRequestID_GeneratedWhenMissing(t *testing.T) {
	var seen string
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		seen = RequestIDFrom(r)
	}), RequestID(func() string { return "gen-1" }))

	rec := do(h, nil)

	if seen != "gen-1" || rec.Header().Get("X-Request-ID") != "gen-1" {
		t.Fatalf("ctx=%q header=%q", seen, rec.Header().Get("X-Request-ID"))
	}
}

func TestRequestID_KeepsIncoming(t *testing.T) {
	calls := 0
	var seen string
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		seen = RequestIDFrom(r)
	}), RequestID(func() string { calls++; return "gen" }))

	rec := do(h, func(r *http.Request) { r.Header.Set("X-Request-ID", "from-client") })

	if seen != "from-client" || rec.Header().Get("X-Request-ID") != "from-client" {
		t.Fatalf("ctx=%q header=%q", seen, rec.Header().Get("X-Request-ID"))
	}
	if calls != 0 {
		t.Fatal("generator must not be called when the client sent an id")
	}
}

func TestRequestIDFrom_EmptyWithoutMiddleware(t *testing.T) {
	req := httptest.NewRequest(http.MethodGet, "/", nil)
	if got := RequestIDFrom(req); got != "" {
		t.Fatalf("got %q", got)
	}
}

func TestRecover_PanicBecomes500_AndServerSurvives(t *testing.T) {
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		panic("boom")
	}), Recover())

	for i := 0; i < 3; i++ {
		rec := do(h, nil)
		if rec.Code != http.StatusInternalServerError || rec.Body.String() != "internal error\n" {
			t.Fatalf("run %d: code=%d body=%q", i, rec.Code, rec.Body.String())
		}
	}
}

func TestRecover_AfterPartialWrite_KeepsStatus(t *testing.T) {
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.WriteHeader(http.StatusAccepted)
		_, _ = w.Write([]byte("partial"))
		panic("late")
	}), Recover())

	rec := do(h, nil)

	if rec.Code != http.StatusAccepted {
		t.Fatalf("code = %d, want 202", rec.Code)
	}
	if strings.Contains(rec.Body.String(), "internal error") {
		t.Fatalf("error text appended to a started response: %q", rec.Body.String())
	}
}

func TestRecover_AbortHandlerIsRethrown(t *testing.T) {
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		panic(http.ErrAbortHandler)
	}), Recover())

	defer func() {
		if rec := recover(); rec != http.ErrAbortHandler {
			t.Fatalf("recovered %v, want http.ErrAbortHandler", rec)
		}
	}()
	do(h, nil)
	t.Fatal("expected panic to propagate")
}

func TestRecover_NoPanic_PassesThrough(t *testing.T) {
	rec := do(Chain(http.HandlerFunc(ok), Recover()), nil)
	if rec.Code != 200 || rec.Body.String() != "ok" {
		t.Fatalf("code=%d body=%q", rec.Code, rec.Body.String())
	}
}

func TestBearerAuth(t *testing.T) {
	called := 0
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		called++
		ok(w, r)
	}), BearerAuth("s3cret"))

	cases := []struct {
		name   string
		header string
		want   int
	}{
		{"valid", "Bearer s3cret", 200},
		{"wrong token", "Bearer nope", 401},
		{"no header", "", 401},
		{"wrong scheme", "Basic s3cret", 401},
		{"prefix of token", "Bearer s3cre", 401},
		{"token plus suffix", "Bearer s3cret!", 401},
		{"lowercase scheme", "bearer s3cret", 401},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			before := called
			rec := do(h, func(r *http.Request) {
				if tc.header != "" {
					r.Header.Set("Authorization", tc.header)
				}
			})
			if rec.Code != tc.want {
				t.Fatalf("code = %d, want %d", rec.Code, tc.want)
			}
			if tc.want == 401 {
				if rec.Header().Get("WWW-Authenticate") != "Bearer" {
					t.Fatalf("WWW-Authenticate = %q", rec.Header().Get("WWW-Authenticate"))
				}
				if called != before {
					t.Fatal("handler must not run for rejected requests")
				}
			}
		})
	}
}

func TestFullChain_PanicInAuthedHandlerStillHasRequestID(t *testing.T) {
	h := Chain(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		panic("boom")
	}), RequestID(func() string { return "id-9" }), Recover(), BearerAuth("t"))

	rec := do(h, func(r *http.Request) { r.Header.Set("Authorization", "Bearer t") })

	if rec.Code != 500 || rec.Header().Get("X-Request-ID") != "id-9" {
		t.Fatalf("code=%d id=%q", rec.Code, rec.Header().Get("X-Request-ID"))
	}
}
