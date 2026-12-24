package httplesson

import (
	"fmt"
	"io"
	"net/http"
	"net/http/httptest"
)

func Example_recorder() {
	h := http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("X-Demo", "1")
		w.WriteHeader(http.StatusCreated)
		fmt.Fprint(w, "created")
	})
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, httptest.NewRequest("POST", "/x", nil))
	fmt.Println(rec.Code, rec.Header().Get("X-Demo"), rec.Body.String())
	// Output: 201 1 created
}

func Example_implicitStatus200() {
	h := http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		fmt.Fprint(w, "hi") // WriteHeader не вызывали: статус 200
	})
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, httptest.NewRequest("GET", "/", nil))
	fmt.Println(rec.Code)
	// Output: 200
}

func Example_patternsWithMethodAndPathValue() {
	mux := http.NewServeMux()
	mux.HandleFunc("GET /items/{id}", func(w http.ResponseWriter, r *http.Request) {
		fmt.Fprint(w, "item ", r.PathValue("id"))
	})
	for _, req := range [][2]string{{"GET", "/items/42"}, {"DELETE", "/items/42"}, {"GET", "/other"}} {
		rec := httptest.NewRecorder()
		mux.ServeHTTP(rec, httptest.NewRequest(req[0], req[1], nil))
		fmt.Println(req[0], req[1], rec.Code)
	}
	// Output:
	// GET /items/42 200
	// DELETE /items/42 405
	// GET /other 404
}

func Example_realServerAndClient() {
	srv := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		fmt.Fprintf(w, "method=%s q=%s", r.Method, r.URL.Query().Get("q"))
	}))
	defer srv.Close()

	resp, err := http.Get(srv.URL + "/?q=go")
	if err != nil {
		fmt.Println(err)
		return
	}
	defer resp.Body.Close() // всегда закрывай тело ответа
	body, _ := io.ReadAll(resp.Body)
	fmt.Println(resp.StatusCode, string(body))
	// Output: 200 method=GET q=go
}

func Example_clientDoesNotFailOn404() {
	srv := httptest.NewServer(http.NotFoundHandler())
	defer srv.Close()
	resp, err := http.Get(srv.URL)
	fmt.Println(err, resp.StatusCode) // err == nil: проверяй статус сам
	resp.Body.Close()
	// Output: <nil> 404
}
