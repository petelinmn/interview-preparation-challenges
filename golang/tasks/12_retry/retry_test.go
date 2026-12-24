package retry

import (
	"context"
	"errors"
	"strings"
	"testing"
	"testing/synctest"
	"time"
)

var errTemp = errors.New("temporary failure")

func policy(attempts int) Policy {
	return Policy{MaxAttempts: attempts, BaseDelay: 100 * time.Millisecond}
}

func TestDo_SuccessFirstTry(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		calls := 0
		err := Do(context.Background(), policy(3), func(context.Context) error { calls++; return nil })

		if err != nil || calls != 1 {
			t.Fatalf("err=%v calls=%d", err, calls)
		}
	})
}

func TestDo_InvalidPolicy(t *testing.T) {
	calls := 0
	err := Do(context.Background(), Policy{MaxAttempts: 0}, func(context.Context) error { calls++; return nil })
	if err == nil || calls != 0 {
		t.Fatalf("err=%v calls=%d", err, calls)
	}
}

func TestDo_ExponentialPauses(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		start := time.Now()
		var at []time.Duration

		err := Do(context.Background(), policy(4), func(context.Context) error {
			at = append(at, time.Since(start))
			return errTemp
		})

		want := []time.Duration{0, 100 * time.Millisecond, 300 * time.Millisecond, 700 * time.Millisecond}
		if len(at) != 4 {
			t.Fatalf("attempts at %v", at)
		}
		for i := range want {
			if at[i] != want[i] {
				t.Fatalf("attempt %d at %v, want %v (all: %v)", i+1, at[i], want[i], at)
			}
		}
		if !errors.Is(err, errTemp) {
			t.Fatalf("err = %v", err)
		}
		if time.Since(start) != 700*time.Millisecond {
			t.Fatalf("total %v: must not sleep after the last attempt", time.Since(start))
		}
	})
}

func TestDo_MaxDelayCapsPause(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		p := Policy{MaxAttempts: 6, BaseDelay: 100 * time.Millisecond, MaxDelay: 250 * time.Millisecond}
		start := time.Now()

		_ = Do(context.Background(), p, func(context.Context) error { return errTemp })

		// паузы: 100, 200, 250, 250, 250
		if got := time.Since(start); got != 1050*time.Millisecond {
			t.Fatalf("total %v, want 1.05s", got)
		}
	})
}

func TestDo_SucceedsAfterRetries(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		calls := 0
		start := time.Now()

		err := Do(context.Background(), policy(5), func(context.Context) error {
			calls++
			if calls < 3 {
				return errTemp
			}
			return nil
		})

		if err != nil || calls != 3 {
			t.Fatalf("err=%v calls=%d", err, calls)
		}
		if time.Since(start) != 300*time.Millisecond {
			t.Fatalf("elapsed %v, want 300ms", time.Since(start))
		}
	})
}

func TestDo_ExhaustedWrapsLastError(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		n := 0
		err := Do(context.Background(), policy(3), func(context.Context) error {
			n++
			return errors.Join(errTemp, errors.New("attempt"))
		})

		if !errors.Is(err, errTemp) {
			t.Fatalf("original error lost: %v", err)
		}
		if !strings.Contains(err.Error(), "3") {
			t.Fatalf("message %q must contain the attempts count", err)
		}
		if n != 3 {
			t.Fatalf("calls = %d", n)
		}
	})
}

func TestDo_PermanentStopsImmediately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		bad := errors.New("bad request")
		calls := 0

		err := Do(context.Background(), policy(5), func(context.Context) error {
			calls++
			return Permanent(bad)
		})

		if calls != 1 || !errors.Is(err, bad) {
			t.Fatalf("calls=%d err=%v", calls, err)
		}
	})
}

func TestPermanent_Helpers(t *testing.T) {
	if Permanent(nil) != nil {
		t.Fatal("Permanent(nil) must be nil")
	}
	wrapped := errors.Join(errors.New("ctx"), Permanent(errTemp))
	if !IsPermanent(wrapped) || IsPermanent(errTemp) || IsPermanent(nil) {
		t.Fatal("IsPermanent must see through wrappers and be false for plain errors")
	}
}

func TestDo_RetryableFilter(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		fatal := errors.New("fatal")
		p := policy(5)
		p.Retryable = func(err error) bool { return !errors.Is(err, fatal) }
		calls := 0

		err := Do(context.Background(), p, func(context.Context) error {
			calls++
			if calls == 2 {
				return fatal
			}
			return errTemp
		})

		if calls != 2 || !errors.Is(err, fatal) {
			t.Fatalf("calls=%d err=%v", calls, err)
		}
	})
}

func TestDo_ContextCanceledBeforeStart(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	calls := 0

	err := Do(ctx, policy(3), func(context.Context) error { calls++; return nil })

	if !errors.Is(err, context.Canceled) || calls != 0 {
		t.Fatalf("err=%v calls=%d", err, calls)
	}
}

func TestDo_ContextCanceledDuringPause(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithTimeout(context.Background(), 150*time.Millisecond)
		defer cancel()
		calls := 0
		start := time.Now()

		err := Do(ctx, Policy{MaxAttempts: 5, BaseDelay: time.Second}, func(context.Context) error {
			calls++
			return errTemp
		})

		if calls != 1 {
			t.Fatalf("calls = %d", calls)
		}
		if !errors.Is(err, context.DeadlineExceeded) || !errors.Is(err, errTemp) {
			t.Fatalf("err = %v, want both DeadlineExceeded and the last error", err)
		}
		if time.Since(start) != 150*time.Millisecond {
			t.Fatalf("returned after %v, want right at the deadline", time.Since(start))
		}
	})
}

func TestDo_ContextCanceledDuringAttempt(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		calls := 0

		err := Do(ctx, policy(5), func(ctx context.Context) error {
			calls++
			cancel()
			return errTemp
		})

		if calls != 1 || !errors.Is(err, context.Canceled) || !errors.Is(err, errTemp) {
			t.Fatalf("calls=%d err=%v", calls, err)
		}
	})
}

func TestDo_PassesContextToFn(t *testing.T) {
	type key struct{}
	ctx := context.WithValue(context.Background(), key{}, "v")
	var got any

	_ = Do(ctx, policy(1), func(ctx context.Context) error { got = ctx.Value(key{}); return nil })

	if got != "v" {
		t.Fatalf("fn got a different context: %v", got)
	}
}
