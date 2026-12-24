package lazyinit

import (
	"context"
	"errors"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

func TestInitRunsOnceAndSuccessIsCached(t *testing.T) {
	var calls atomic.Int32
	l := NewLazy(func() (int, error) { calls.Add(1); return 42, nil })
	for i := 0; i < 5; i++ {
		if v, err := l.Get(); err != nil || v != 42 {
			t.Fatalf("got %v %v", v, err)
		}
	}
	if calls.Load() != 1 {
		t.Fatalf("calls = %d", calls.Load())
	}
}

func TestErrorIsNotCached(t *testing.T) {
	var calls atomic.Int32
	boom := errors.New("boom")
	l := NewLazy(func() (string, error) {
		if calls.Add(1) < 3 {
			return "", boom
		}
		return "ok", nil
	})
	for i := 0; i < 2; i++ {
		if _, err := l.Get(); !errors.Is(err, boom) {
			t.Fatalf("attempt %d: err = %v", i, err)
		}
	}
	if v, err := l.Get(); err != nil || v != "ok" {
		t.Fatalf("got %v %v", v, err)
	}
	if v, _ := l.Get(); v != "ok" || calls.Load() != 3 {
		t.Fatalf("calls = %d", calls.Load())
	}
}

func TestConcurrentGetsShareOneInit(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		l := NewLazy(func() (int, error) {
			calls.Add(1)
			time.Sleep(time.Second)
			return 7, nil
		})
		var wg sync.WaitGroup
		for i := 0; i < 10; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				if v, err := l.Get(); err != nil || v != 7 {
					t.Errorf("got %v %v", v, err)
				}
			}()
		}
		wg.Wait()
		if calls.Load() != 1 {
			t.Fatalf("init ran %d times", calls.Load())
		}
	})
}

func TestWaitersShareTheFailureOfTheLeader(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		boom := errors.New("boom")
		l := NewLazy(func() (int, error) {
			calls.Add(1)
			time.Sleep(time.Second)
			return 0, boom
		})
		var wg sync.WaitGroup
		for i := 0; i < 5; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				if _, err := l.Get(); !errors.Is(err, boom) {
					t.Errorf("err = %v", err)
				}
			}()
		}
		wg.Wait()
		if calls.Load() != 1 {
			t.Fatalf("one failed flight must serve all waiters, calls = %d", calls.Load())
		}
	})
}

func TestPanicPropagatesWaitersGetErrorAndRetryWorks(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		l := NewLazy(func() (int, error) {
			if calls.Add(1) == 1 {
				time.Sleep(time.Second)
				panic("kaboom")
			}
			return 5, nil
		})
		var waiterErr error
		var wg sync.WaitGroup
		wg.Add(2)
		go func() {
			defer wg.Done()
			defer func() {
				if r := recover(); r != "kaboom" {
					t.Errorf("leader must see the panic, got %v", r)
				}
			}()
			_, _ = l.Get()
		}()
		synctest.Wait()
		go func() {
			defer wg.Done()
			_, waiterErr = l.Get()
		}()
		wg.Wait()
		if !errors.Is(waiterErr, ErrInitPanicked) {
			t.Fatalf("waiter err = %v", waiterErr)
		}
		if v, err := l.Get(); err != nil || v != 5 {
			t.Fatalf("retry got %v %v", v, err)
		}
	})
}

func TestGetCtxCanLeaveWithoutCancellingInit(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		l := NewLazy(func() (int, error) {
			calls.Add(1)
			time.Sleep(10 * time.Second)
			return 9, nil
		})
		ctx, cancel := context.WithTimeout(context.Background(), time.Second)
		defer cancel()
		if _, err := l.GetCtx(ctx); !errors.Is(err, context.DeadlineExceeded) {
			t.Fatalf("err = %v", err)
		}
		time.Sleep(10 * time.Second)
		if v, err := l.GetCtx(context.Background()); err != nil || v != 9 {
			t.Fatalf("got %v %v", v, err)
		}
		if calls.Load() != 1 {
			t.Fatalf("init ran %d times", calls.Load())
		}
	})
}

func TestGetCtxSecondWaiterJoinsRunningInit(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		l := NewLazy(func() (int, error) {
			calls.Add(1)
			time.Sleep(5 * time.Second)
			return 1, nil
		})
		ctx, cancel := context.WithCancel(context.Background())
		go func() { _, _ = l.GetCtx(ctx) }()
		synctest.Wait()
		cancel()
		if v, err := l.GetCtx(context.Background()); err != nil || v != 1 || calls.Load() != 1 {
			t.Fatalf("got %v %v calls %d", v, err, calls.Load())
		}
	})
}

func TestReset(t *testing.T) {
	var calls atomic.Int32
	l := NewLazy(func() (int, error) { return int(calls.Add(1)), nil })
	a, _ := l.Get()
	l.Reset()
	b, _ := l.Get()
	if a != 1 || b != 2 {
		t.Fatalf("a = %d, b = %d", a, b)
	}
}

func TestTTLValueRefreshesAfterExpiry(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		v := NewTTLValue(10*time.Second, func() (int, error) { return int(calls.Add(1)), nil })
		if got, _ := v.Get(); got != 1 {
			t.Fatalf("got %d", got)
		}
		time.Sleep(9 * time.Second)
		if got, _ := v.Get(); got != 1 {
			t.Fatalf("still fresh, got %d", got)
		}
		time.Sleep(time.Second)
		if got, _ := v.Get(); got != 2 {
			t.Fatalf("expired, got %d", got)
		}
	})
}

func TestTTLValueServesStaleOnError(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		boom := errors.New("backend down")
		v := NewTTLValue(time.Second, func() (string, error) {
			if calls.Add(1) == 1 {
				return "v1", nil
			}
			return "", boom
		})
		_, _ = v.Get()
		if v.LastErr() != nil {
			t.Fatal("no error yet")
		}
		time.Sleep(2 * time.Second)
		got, err := v.Get()
		if err != nil || got != "v1" {
			t.Fatalf("stale value expected, got %q %v", got, err)
		}
		if !errors.Is(v.LastErr(), boom) {
			t.Fatalf("LastErr = %v", v.LastErr())
		}
	})
}

func TestTTLValueFirstFailureIsReturned(t *testing.T) {
	boom := errors.New("boom")
	v := NewTTLValue(time.Second, func() (int, error) { return 0, boom })
	if _, err := v.Get(); !errors.Is(err, boom) {
		t.Fatalf("err = %v", err)
	}
}
