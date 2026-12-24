package ctxlesson

import (
	"context"
	"errors"
	"testing"
	"testing/synctest"
	"time"
)

func TestSleepCtx(t *testing.T) {
	t.Run("sleeps full duration", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			start := time.Now()
			if err := SleepCtx(context.Background(), 5*time.Second); err != nil || time.Since(start) != 5*time.Second {
				t.Fatalf("err=%v elapsed=%v", err, time.Since(start))
			}
		})
	})
	t.Run("cancel interrupts", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ctx, cancel := context.WithCancel(context.Background())
			time.AfterFunc(time.Second, cancel)
			start := time.Now()
			err := SleepCtx(ctx, 10*time.Second)
			if !errors.Is(err, context.Canceled) || time.Since(start) != time.Second {
				t.Fatalf("err=%v elapsed=%v", err, time.Since(start))
			}
		})
	})
	t.Run("deadline", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ctx, cancel := context.WithTimeout(context.Background(), time.Second)
			defer cancel()
			err := SleepCtx(ctx, 5*time.Second)
			if !errors.Is(err, context.DeadlineExceeded) {
				t.Fatalf("err=%v", err)
			}
		})
	})
	t.Run("already cancelled", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			ctx, cancel := context.WithCancel(context.Background())
			cancel()
			for i := 0; i < 20; i++ { // select выбирает случайно: прогоняем много раз
				if err := SleepCtx(ctx, 0); !errors.Is(err, context.Canceled) {
					t.Fatalf("iteration %d: err=%v, want Canceled", i, err)
				}
			}
		})
	})
}

func TestSumUntil(t *testing.T) {
	t.Run("until closed", func(t *testing.T) {
		in := make(chan int, 3)
		in <- 1
		in <- 2
		in <- 3
		close(in)
		if sum, err := SumUntil(context.Background(), in); err != nil || sum != 6 {
			t.Fatalf("sum=%d err=%v", sum, err)
		}
	})
	t.Run("until cancelled", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			in := make(chan int)
			ctx, cancel := context.WithCancel(context.Background())
			go func() {
				in <- 1
				in <- 2
				time.Sleep(time.Second)
				cancel()
			}()
			sum, err := SumUntil(ctx, in)
			if sum != 3 || !errors.Is(err, context.Canceled) {
				t.Fatalf("sum=%d err=%v", sum, err)
			}
		})
	})
}

func TestCallWithTimeout(t *testing.T) {
	t.Run("fast call", func(t *testing.T) {
		got, err := CallWithTimeout(time.Second, func(ctx context.Context) (string, error) { return "ok", nil })
		if err != nil || got != "ok" {
			t.Fatalf("got %q, %v", got, err)
		}
	})
	t.Run("slow call times out", func(t *testing.T) {
		synctest.Test(t, func(t *testing.T) {
			start := time.Now()
			got, err := CallWithTimeout(2*time.Second, func(ctx context.Context) (string, error) {
				<-ctx.Done()
				return "", ctx.Err()
			})
			if got != "" || !errors.Is(err, context.DeadlineExceeded) || time.Since(start) != 2*time.Second {
				t.Fatalf("got %q, %v after %v", got, err, time.Since(start))
			}
		})
	})
	t.Run("context passed to f has deadline", func(t *testing.T) {
		_, _ = CallWithTimeout(time.Minute, func(ctx context.Context) (string, error) {
			if _, ok := ctx.Deadline(); !ok {
				t.Error("ctx must have a deadline")
			}
			return "", nil
		})
	})
}

func TestUserValue(t *testing.T) {
	ctx := WithUser(context.Background(), "ann")
	if id, ok := UserFrom(ctx); !ok || id != "ann" {
		t.Fatalf("UserFrom = %q, %v", id, ok)
	}
	if _, ok := UserFrom(context.Background()); ok {
		t.Fatal("empty context must have no user")
	}
	// Чужой ключ-строка с тем же именем не должен подходить.
	foreign := context.WithValue(context.Background(), "user", "mallory")
	if _, ok := UserFrom(foreign); ok {
		t.Fatal(`key must be a private type, not the string "user"`)
	}
	// Дочерний контекст наследует значение.
	child, cancel := context.WithCancel(ctx)
	defer cancel()
	if id, ok := UserFrom(child); !ok || id != "ann" {
		t.Fatal("child context must inherit values")
	}
}
