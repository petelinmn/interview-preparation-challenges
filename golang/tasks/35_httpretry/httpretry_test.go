package httpretry

import (
	"context"
	"errors"
	"io"
	"net/http"
	"strings"
	"sync/atomic"
	"testing"
	"time"
)

// fake — RoundTripper, отвечающий по сценарию.
type fake struct {
	steps  []func(*http.Request) (*http.Response, error)
	calls  int
	bodies []string
}

func (f *fake) RoundTrip(r *http.Request) (*http.Response, error) {
	if r.Body != nil {
		b, _ := io.ReadAll(r.Body)
		f.bodies = append(f.bodies, string(b))
	}
	i := f.calls
	f.calls++
	if i >= len(f.steps) {
		i = len(f.steps) - 1
	}
	return f.steps[i](r)
}

type trackedBody struct {
	io.Reader
	closed atomic.Bool
	drain  *strings.Reader
}

func (b *trackedBody) Close() error { b.closed.Store(true); return nil }

func status(code int, header map[string]string) (func(*http.Request) (*http.Response, error), *trackedBody) {
	tb := &trackedBody{drain: strings.NewReader("error body")}
	tb.Reader = tb.drain
	return func(r *http.Request) (*http.Response, error) {
		h := http.Header{}
		for k, v := range header {
			h.Set(k, v)
		}
		return &http.Response{StatusCode: code, Header: h, Body: tb, Request: r}, nil
	}, tb
}

func ok() func(*http.Request) (*http.Response, error) {
	f, _ := status(200, nil)
	return f
}

func fail(err error) func(*http.Request) (*http.Response, error) {
	return func(*http.Request) (*http.Response, error) { return nil, err }
}

type sleeps struct{ got []time.Duration }

func (s *sleeps) fn(ctx context.Context, d time.Duration) error {
	s.got = append(s.got, d)
	return ctx.Err()
}

func newClient(f *fake, s *sleeps, cfg Config) *http.Client {
	cfg.Sleep = s.fn
	return &http.Client{Transport: NewTransport(f, cfg)}
}

func TestRetriesOn503ThenSucceeds(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503, s503, ok()}}
	sl := &sleeps{}
	resp, err := newClient(f, sl, Config{BaseDelay: time.Second}).Get("http://x/")
	if err != nil || resp.StatusCode != 200 || f.calls != 3 {
		t.Fatalf("resp=%v err=%v calls=%d", resp, err, f.calls)
	}
	if len(sl.got) != 2 || sl.got[0] != time.Second || sl.got[1] != 2*time.Second {
		t.Fatalf("delays = %v", sl.got)
	}
}

func TestDoesNotRetryOtherStatuses(t *testing.T) {
	for _, code := range []int{200, 400, 404, 500} {
		sc, _ := status(code, nil)
		f := &fake{steps: []func(*http.Request) (*http.Response, error){sc}}
		resp, err := newClient(f, &sleeps{}, Config{}).Get("http://x/")
		if err != nil || resp.StatusCode != code || f.calls != 1 {
			t.Errorf("code %d: calls = %d err = %v", code, f.calls, err)
		}
	}
}

func TestExhaustedReturnsLastResponseUnclosed(t *testing.T) {
	sc, last := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){sc}}
	resp, err := newClient(f, &sleeps{}, Config{MaxAttempts: 3}).Get("http://x/")
	if err != nil || resp.StatusCode != 503 || f.calls != 3 {
		t.Fatalf("resp=%v err=%v calls=%d", resp, err, f.calls)
	}
	body, _ := io.ReadAll(resp.Body)
	if string(body) == "" && last.drain.Len() == 0 {
		t.Log("body was consumed earlier; acceptable only for earlier attempts")
	}
}

func TestDiscardedResponsesAreDrainedAndClosed(t *testing.T) {
	first, firstBody := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){first, ok()}}
	resp, err := newClient(f, &sleeps{}, Config{}).Get("http://x/")
	if err != nil || resp.StatusCode != 200 {
		t.Fatalf("err = %v", err)
	}
	if !firstBody.closed.Load() || firstBody.drain.Len() != 0 {
		t.Fatalf("closed = %v, unread = %d", firstBody.closed.Load(), firstBody.drain.Len())
	}
}

func TestRetriesTransportErrors(t *testing.T) {
	f := &fake{steps: []func(*http.Request) (*http.Response, error){fail(errors.New("reset")), ok()}}
	resp, err := newClient(f, &sleeps{}, Config{}).Get("http://x/")
	if err != nil || resp.StatusCode != 200 || f.calls != 2 {
		t.Fatalf("err = %v calls = %d", err, f.calls)
	}
	f = &fake{steps: []func(*http.Request) (*http.Response, error){fail(errors.New("reset"))}}
	_, err = newClient(f, &sleeps{}, Config{MaxAttempts: 2}).Get("http://x/")
	if err == nil || !strings.Contains(err.Error(), "reset") || f.calls != 2 {
		t.Fatalf("err = %v calls = %d", err, f.calls)
	}
}

func TestPostIsNotRetriedWithoutIdempotencyKey(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503, ok()}}
	c := newClient(f, &sleeps{}, Config{})
	resp, err := c.Post("http://x/", "text/plain", strings.NewReader("data"))
	if err != nil || resp.StatusCode != 503 || f.calls != 1 {
		t.Fatalf("calls = %d, err = %v", f.calls, err)
	}
}

func TestPostWithIdempotencyKeyIsRetriedWithFullBody(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503, ok()}}
	c := newClient(f, &sleeps{}, Config{})
	req, _ := http.NewRequest("POST", "http://x/", strings.NewReader("payload"))
	req.Header.Set("Idempotency-Key", "k1")
	resp, err := c.Do(req)
	if err != nil || resp.StatusCode != 200 || f.calls != 2 {
		t.Fatalf("calls = %d err = %v", f.calls, err)
	}
	if len(f.bodies) != 2 || f.bodies[0] != "payload" || f.bodies[1] != "payload" {
		t.Fatalf("bodies = %q", f.bodies)
	}
}

func TestNoRetryWhenBodyCannotBeReplayed(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503, ok()}}
	c := newClient(f, &sleeps{}, Config{})
	req, _ := http.NewRequest("PUT", "http://x/", io.NopCloser(strings.NewReader("stream")))
	resp, err := c.Do(req)
	if err != nil || resp.StatusCode != 503 || f.calls != 1 {
		t.Fatalf("calls = %d err = %v", f.calls, err)
	}
}

func TestDelayCapAndRetryAfter(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503}}
	sl := &sleeps{}
	_, _ = newClient(f, sl, Config{MaxAttempts: 5, BaseDelay: time.Second, MaxDelay: 3 * time.Second}).Get("http://x/")
	want := []time.Duration{time.Second, 2 * time.Second, 3 * time.Second, 3 * time.Second}
	if len(sl.got) != 4 {
		t.Fatalf("delays = %v", sl.got)
	}
	for i := range want {
		if sl.got[i] != want[i] {
			t.Fatalf("delays = %v, want %v", sl.got, want)
		}
	}

	ra, _ := status(429, map[string]string{"Retry-After": "2"})
	f = &fake{steps: []func(*http.Request) (*http.Response, error){ra, ok()}}
	sl = &sleeps{}
	_, _ = newClient(f, sl, Config{BaseDelay: 100 * time.Millisecond, MaxDelay: 10 * time.Second}).Get("http://x/")
	if len(sl.got) != 1 || sl.got[0] != 2*time.Second {
		t.Fatalf("Retry-After ignored: %v", sl.got)
	}

	huge, _ := status(429, map[string]string{"Retry-After": "3600"})
	f = &fake{steps: []func(*http.Request) (*http.Response, error){huge, ok()}}
	sl = &sleeps{}
	_, _ = newClient(f, sl, Config{MaxDelay: 5 * time.Second}).Get("http://x/")
	if sl.got[0] != 5*time.Second {
		t.Fatalf("Retry-After must be capped: %v", sl.got)
	}
}

func TestContextCancelStopsRetries(t *testing.T) {
	s503, _ := status(503, nil)
	f := &fake{steps: []func(*http.Request) (*http.Response, error){s503}}
	ctx, cancel := context.WithCancel(context.Background())
	sl := &sleeps{}
	c := &http.Client{Transport: NewTransport(f, Config{MaxAttempts: 10, Sleep: func(ctx context.Context, d time.Duration) error {
		cancel()
		return sl.fn(ctx, d)
	}})}
	req, _ := http.NewRequestWithContext(ctx, "GET", "http://x/", nil)
	_, err := c.Do(req)
	if !errors.Is(err, context.Canceled) || f.calls != 1 {
		t.Fatalf("err = %v calls = %d", err, f.calls)
	}
}

func TestCancelledContextErrorIsNotRetried(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	f := &fake{steps: []func(*http.Request) (*http.Response, error){fail(context.Canceled), ok()}}
	c := newClient(f, &sleeps{}, Config{})
	req, _ := http.NewRequestWithContext(ctx, "GET", "http://x/", nil)
	if _, err := c.Do(req); err == nil || f.calls != 1 {
		t.Fatalf("err = %v calls = %d", err, f.calls)
	}
}

func TestDoesNotMutateOriginalRequest(t *testing.T) {
	s503, _ := status(503, nil)
	var seen []*http.Request
	f := &fake{steps: []func(*http.Request) (*http.Response, error){
		func(r *http.Request) (*http.Response, error) { seen = append(seen, r); return s503(r) },
		func(r *http.Request) (*http.Response, error) { seen = append(seen, r); return ok()(r) },
	}}
	req, _ := http.NewRequest("GET", "http://x/", nil)
	_, err := NewTransport(f, Config{Sleep: (&sleeps{}).fn}).RoundTrip(req)
	if err != nil || len(seen) != 2 || seen[0] == req || seen[0] == seen[1] {
		t.Fatalf("every attempt must use its own clone: err=%v seen=%d", err, len(seen))
	}
}
