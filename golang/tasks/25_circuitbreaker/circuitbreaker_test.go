package circuitbreaker

import (
	"errors"
	"sync"
	"testing"
	"testing/synctest"
	"time"
)

var errBoom = errors.New("boom")

func fail() error { return errBoom }
func ok() error   { return nil }

func trip(t *testing.T, b *Breaker, n int) {
	t.Helper()
	for i := 0; i < n; i++ {
		_ = b.Do(fail)
	}
}

func TestOpensAfterThresholdConsecutiveFailures(t *testing.T) {
	b := New(Config{Threshold: 3, Cooldown: time.Minute})
	trip(t, b, 2)
	if b.State() != Closed {
		t.Fatal("must stay closed below threshold")
	}
	_ = b.Do(ok)
	trip(t, b, 2)
	if b.State() != Closed {
		t.Fatal("a success must reset the counter")
	}
	trip(t, b, 1)
	if b.State() != Open {
		t.Fatalf("state = %v, want open", b.State())
	}
}

func TestOpenRejectsWithoutCalling(t *testing.T) {
	b := New(Config{Threshold: 1, Cooldown: time.Minute})
	trip(t, b, 1)
	called := false
	err := b.Do(func() error { called = true; return nil })
	if !errors.Is(err, ErrOpen) || called {
		t.Fatalf("err = %v, called = %v", err, called)
	}
}

func TestErrorIsReturnedAsIs(t *testing.T) {
	b := New(Config{})
	if err := b.Do(fail); !errors.Is(err, errBoom) {
		t.Fatalf("err = %v", err)
	}
}

func TestCooldownMovesToHalfOpenByTime(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := New(Config{Threshold: 1, Cooldown: 10 * time.Second})
		trip(t, b, 1)
		time.Sleep(9 * time.Second)
		if b.State() != Open {
			t.Fatalf("state = %v", b.State())
		}
		time.Sleep(time.Second)
		if b.State() != HalfOpen {
			t.Fatalf("state = %v", b.State())
		}
	})
}

func TestSuccessfulProbeCloses(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := New(Config{Threshold: 2, Cooldown: time.Second})
		trip(t, b, 2)
		time.Sleep(time.Second)
		if err := b.Do(ok); err != nil {
			t.Fatal(err)
		}
		if b.State() != Closed {
			t.Fatalf("state = %v", b.State())
		}
		trip(t, b, 1)
		if b.State() != Closed {
			t.Fatal("counters must be reset after closing")
		}
	})
}

func TestFailedProbeReopensWithFreshCooldown(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := New(Config{Threshold: 1, Cooldown: 10 * time.Second})
		trip(t, b, 1)
		time.Sleep(10 * time.Second)
		_ = b.Do(fail)
		if b.State() != Open {
			t.Fatalf("state = %v", b.State())
		}
		time.Sleep(9 * time.Second)
		if b.State() != Open {
			t.Fatal("cooldown must restart")
		}
		time.Sleep(time.Second)
		if b.State() != HalfOpen {
			t.Fatalf("state = %v", b.State())
		}
	})
}

func TestHalfOpenLimitsConcurrentProbes(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := New(Config{Threshold: 1, Cooldown: time.Second, HalfOpenMax: 1})
		trip(t, b, 1)
		time.Sleep(time.Second)
		release := make(chan struct{})
		var wg sync.WaitGroup
		wg.Add(1)
		go func() {
			defer wg.Done()
			_ = b.Do(func() error { <-release; return nil })
		}()
		synctest.Wait()
		if err := b.Do(ok); !errors.Is(err, ErrTooManyProbes) {
			t.Fatalf("err = %v", err)
		}
		close(release)
		wg.Wait()
		if b.State() != Closed {
			t.Fatalf("state = %v", b.State())
		}
	})
}

func TestIsFailureFilter(t *testing.T) {
	notFound := errors.New("not found")
	b := New(Config{Threshold: 1, IsFailure: func(err error) bool { return !errors.Is(err, notFound) }})
	for i := 0; i < 5; i++ {
		if err := b.Do(func() error { return notFound }); !errors.Is(err, notFound) {
			t.Fatalf("err = %v", err)
		}
	}
	if b.State() != Closed {
		t.Fatal("ignored errors must not open the breaker")
	}
	_ = b.Do(fail)
	if b.State() != Open {
		t.Fatal("real failure must open it")
	}
}

func TestPanicCountsAsFailureAndIsRethrown(t *testing.T) {
	b := New(Config{Threshold: 1})
	func() {
		defer func() {
			if recover() == nil {
				t.Error("panic must propagate")
			}
		}()
		_ = b.Do(func() error { panic("oops") })
	}()
	if b.State() != Open {
		t.Fatalf("state = %v", b.State())
	}
}

func TestPanicInProbeDoesNotLeakTheProbeSlot(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := New(Config{Threshold: 1, Cooldown: time.Second})
		trip(t, b, 1)
		time.Sleep(time.Second)
		func() {
			defer func() { _ = recover() }()
			_ = b.Do(func() error { panic("x") })
		}()
		time.Sleep(time.Second)
		if err := b.Do(ok); err != nil {
			t.Fatalf("probe slot leaked: %v", err)
		}
	})
}

func TestDefaults(t *testing.T) {
	b := New(Config{})
	trip(t, b, 4)
	if b.State() != Closed {
		t.Fatal("default threshold is 5")
	}
	trip(t, b, 1)
	if b.State() != Open {
		t.Fatal("default threshold is 5")
	}
	if Closed.String() != "closed" || Open.String() != "open" || HalfOpen.String() != "half-open" {
		t.Fatal("state names are wrong")
	}
}

func TestConcurrentCalls(t *testing.T) {
	b := New(Config{Threshold: 1000})
	var wg sync.WaitGroup
	for i := 0; i < 20; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for j := 0; j < 200; j++ {
				_ = b.Do(ok)
				_ = b.State()
			}
		}()
	}
	wg.Wait()
}
