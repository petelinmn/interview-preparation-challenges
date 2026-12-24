package ratelimit

import (
	"context"
	"errors"
	"sync"
	"testing"
	"testing/synctest"
	"time"
)

func mustNew(t *testing.T, capacity int, every time.Duration) *Limiter {
	t.Helper()
	l, err := New(capacity, every)
	if err != nil {
		t.Fatal(err)
	}
	return l
}

func TestNew_Validation(t *testing.T) {
	if _, err := New(0, time.Second); err == nil {
		t.Error("capacity 0 must fail")
	}
	if _, err := New(1, 0); err == nil {
		t.Error("refillEvery 0 must fail")
	}
	if _, err := New(1, -time.Second); err == nil {
		t.Error("negative refillEvery must fail")
	}
}

func TestAllow_BurstThenDenied(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 3, time.Second)

		for i := 0; i < 3; i++ {
			if !l.Allow("a") {
				t.Fatalf("request %d must pass", i)
			}
		}
		if l.Allow("a") {
			t.Fatal("4th request must be denied")
		}
	})
}

func TestAllow_RefillsOneTokenPerInterval(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 2, time.Second)
		l.Allow("a")
		l.Allow("a")

		time.Sleep(999 * time.Millisecond)
		if l.Allow("a") {
			t.Fatal("token appeared too early")
		}
		time.Sleep(time.Millisecond)
		if !l.Allow("a") {
			t.Fatal("token must be available after one interval")
		}
		if l.Allow("a") {
			t.Fatal("only one token was added")
		}
	})
}

func TestAllow_NeverExceedsCapacityAfterLongIdle(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 3, time.Second)
		l.Allow("a")

		time.Sleep(time.Hour)

		allowed := 0
		for i := 0; i < 10; i++ {
			if l.Allow("a") {
				allowed++
			}
		}
		if allowed != 3 {
			t.Fatalf("allowed %d after a long idle, want exactly the capacity (3)", allowed)
		}
	})
}

func TestAllow_KeysAreIndependent(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 1, time.Minute)

		if !l.Allow("a") || l.Allow("a") {
			t.Fatal("key a: want one token")
		}
		if !l.Allow("b") {
			t.Fatal("key b must have its own bucket")
		}
	})
}

func TestAllow_ConcurrentNeverOverIssues(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 10, time.Hour)
		var wg sync.WaitGroup
		var mu sync.Mutex
		allowed := 0

		for i := 0; i < 200; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				if l.Allow("shared") {
					mu.Lock()
					allowed++
					mu.Unlock()
				}
			}()
		}
		wg.Wait()

		if allowed != 10 {
			t.Fatalf("allowed %d, want exactly 10", allowed)
		}
	})
}

func TestLen_ForgetsIdleKeys(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 2, time.Second)
		l.Allow("a")
		l.Allow("b")
		l.Allow("b")
		if l.Len() != 2 {
			t.Fatalf("Len = %d, want 2", l.Len())
		}

		time.Sleep(time.Second) // a снова полон, b ещё нет
		if l.Len() != 1 {
			t.Fatalf("Len = %d, want 1 (a refilled and must be forgotten)", l.Len())
		}

		time.Sleep(2 * time.Second)
		if l.Len() != 0 {
			t.Fatalf("Len = %d, want 0", l.Len())
		}
		// Забытый ключ ведёт себя как новый: полное ведро.
		if !l.Allow("a") || !l.Allow("a") || l.Allow("a") {
			t.Fatal("a forgotten key must start with a full bucket")
		}
	})
}

func TestWait_BlocksUntilTokenAvailable(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 1, time.Second)
		l.Allow("a")
		start := time.Now()

		if err := l.Wait(context.Background(), "a"); err != nil {
			t.Fatal(err)
		}

		if got := time.Since(start); got != time.Second {
			t.Fatalf("waited %v, want exactly 1s", got)
		}
	})
}

func TestWait_ImmediateWhenTokenExists(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 2, time.Second)
		start := time.Now()

		if err := l.Wait(context.Background(), "a"); err != nil {
			t.Fatal(err)
		}
		if time.Since(start) != 0 {
			t.Fatal("must not wait when a token is available")
		}
	})
}

func TestWait_ContextCancelled_DoesNotTakeToken(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 1, time.Minute)
		l.Allow("a")
		ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
		defer cancel()

		err := l.Wait(ctx, "a")

		if !errors.Is(err, context.DeadlineExceeded) {
			t.Fatalf("err = %v, want DeadlineExceeded", err)
		}
		time.Sleep(50 * time.Second) // до появления токена остаётся 0
		if !l.Allow("a") {
			t.Fatal("the canceled Wait must not have consumed the token")
		}
	})
}

func TestWait_CanceledBeforeCall(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 5, time.Second)
		ctx, cancel := context.WithCancel(context.Background())
		cancel()

		if err := l.Wait(ctx, "a"); !errors.Is(err, context.Canceled) {
			t.Fatalf("err = %v", err)
		}
	})
}

func TestWait_SeveralWaitersAreServedOneByOne(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 1, time.Second)
		l.Allow("a")
		start := time.Now()
		var mu sync.Mutex
		var times []time.Duration
		var wg sync.WaitGroup

		for i := 0; i < 3; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				if err := l.Wait(context.Background(), "a"); err != nil {
					t.Error(err)
					return
				}
				mu.Lock()
				times = append(times, time.Since(start))
				mu.Unlock()
			}()
		}
		wg.Wait()

		want := []time.Duration{time.Second, 2 * time.Second, 3 * time.Second}
		if len(times) != 3 || times[0] != want[0] || times[1] != want[1] || times[2] != want[2] {
			t.Fatalf("served at %v, want %v", times, want)
		}
	})
}

func TestAllow_FractionalIntervalsAccumulate(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := mustNew(t, 2, time.Second)
		l.Allow("a")
		l.Allow("a") // ведро пусто, пополнение отсчитывается от t=0

		time.Sleep(1500 * time.Millisecond)
		if !l.Allow("a") {
			t.Fatal("1.5 intervals: one token expected")
		}
		if l.Allow("a") {
			t.Fatal("1.5 intervals: only one token expected")
		}

		// Токен «набегает» в t=2s (отсчёт шёл от t=1s), а не в t=2.5s:
		// дробная часть интервала не должна теряться.
		time.Sleep(500 * time.Millisecond)
		if !l.Allow("a") {
			t.Fatal("token expected at t=2s: the fractional part of the interval was lost")
		}
	})
}
