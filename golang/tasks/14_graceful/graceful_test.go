package graceful

import (
	"context"
	"errors"
	"io"
	"net"
	"net/http"
	"testing"
	"time"
)

func listen(t *testing.T) net.Listener {
	t.Helper()
	ln, err := net.Listen("tcp", "127.0.0.1:0")
	if err != nil {
		t.Fatal(err)
	}
	return ln
}

func get(url string) (string, error) {
	client := &http.Client{Timeout: 5 * time.Second}
	resp, err := client.Get(url)
	if err != nil {
		return "", err
	}
	defer resp.Body.Close()
	body, err := io.ReadAll(resp.Body)
	return string(body), err
}

func waitDone(t *testing.T, ch <-chan error) error {
	t.Helper()
	select {
	case err := <-ch:
		return err
	case <-time.After(5 * time.Second):
		t.Fatal("Run did not return in time")
		return nil
	}
}

func TestRun_ServesRequestsAndStopsOnCancel(t *testing.T) {
	ln := listen(t)
	srv := &http.Server{Handler: http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		_, _ = io.WriteString(w, "hello")
	})}
	ctx, cancel := context.WithCancel(context.Background())
	done := make(chan error, 1)
	go func() { done <- Run(ctx, srv, ln, time.Second) }()

	body, err := get("http://" + ln.Addr().String())
	if err != nil || body != "hello" {
		t.Fatalf("body=%q err=%v", body, err)
	}

	cancel()
	if err := waitDone(t, done); err != nil {
		t.Fatalf("Run = %v, want nil", err)
	}
}

func TestRun_InFlightRequestCompletesAfterCancel(t *testing.T) {
	ln := listen(t)
	started := make(chan struct{})
	release := make(chan struct{})
	srv := &http.Server{Handler: http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		close(started)
		<-release
		_, _ = io.WriteString(w, "finished")
	})}
	ctx, cancel := context.WithCancel(context.Background())
	done := make(chan error, 1)
	go func() { done <- Run(ctx, srv, ln, 5*time.Second) }()

	type reply struct {
		body string
		err  error
	}
	replies := make(chan reply, 1)
	go func() {
		b, err := get("http://" + ln.Addr().String())
		replies <- reply{b, err}
	}()
	<-started

	cancel() // остановка началась, запрос ещё выполняется

	select {
	case err := <-done:
		t.Fatalf("Run returned (%v) while a request was still in flight", err)
	case <-time.After(150 * time.Millisecond):
	}

	// Новые соединения уже не принимаются.
	deadline := time.Now().Add(2 * time.Second)
	for {
		c, err := net.DialTimeout("tcp", ln.Addr().String(), 200*time.Millisecond)
		if err != nil {
			break
		}
		_ = c.Close()
		if time.Now().After(deadline) {
			t.Fatal("new connections are still accepted during shutdown")
		}
		time.Sleep(10 * time.Millisecond)
	}

	close(release)
	r := <-replies
	if r.err != nil || r.body != "finished" {
		t.Fatalf("in-flight request: body=%q err=%v", r.body, r.err)
	}
	if err := waitDone(t, done); err != nil {
		t.Fatalf("Run = %v, want nil", err)
	}
}

func TestRun_ForcesStopAfterTimeout(t *testing.T) {
	ln := listen(t)
	started := make(chan struct{})
	handlerDone := make(chan struct{})
	srv := &http.Server{Handler: http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		close(started)
		defer close(handlerDone)
		<-r.Context().Done() // зависший запрос: ждёт, пока соединение оборвут
	})}
	ctx, cancel := context.WithCancel(context.Background())
	done := make(chan error, 1)
	go func() { done <- Run(ctx, srv, ln, 200*time.Millisecond) }()

	clientErr := make(chan error, 1)
	go func() {
		_, err := get("http://" + ln.Addr().String())
		clientErr <- err
	}()
	<-started
	begin := time.Now()

	cancel()
	err := waitDone(t, done)

	if !errors.Is(err, ErrShutdownTimeout) {
		t.Fatalf("Run = %v, want ErrShutdownTimeout", err)
	}
	if elapsed := time.Since(begin); elapsed < 150*time.Millisecond || elapsed > 3*time.Second {
		t.Fatalf("Run returned after %v, want about the 200ms timeout", elapsed)
	}
	if err := <-clientErr; err == nil {
		t.Fatal("the hung request must be aborted by the forced close")
	}
	select {
	case <-handlerDone:
	case <-time.After(2 * time.Second):
		t.Fatal("the handler was not released after the forced close")
	}
}

func TestRun_ServeFailureReturnedImmediately(t *testing.T) {
	ln := listen(t)
	_ = ln.Close() // Serve сразу упадёт
	srv := &http.Server{Handler: http.NotFoundHandler()}
	done := make(chan error, 1)
	go func() { done <- Run(context.Background(), srv, ln, time.Second) }()

	err := waitDone(t, done)

	if err == nil || errors.Is(err, http.ErrServerClosed) {
		t.Fatalf("Run = %v, want the listener error", err)
	}
}

func TestRun_CanceledContextStillStopsCleanly(t *testing.T) {
	ln := listen(t)
	srv := &http.Server{Handler: http.NotFoundHandler()}
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	done := make(chan error, 1)
	go func() { done <- Run(ctx, srv, ln, time.Second) }()

	if err := waitDone(t, done); err != nil {
		t.Fatalf("Run = %v, want nil", err)
	}
}
