package semaphore

import (
	"context"
	"errors"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

var bg = context.Background()

func TestAcquireAndRelease(t *testing.T) {
	s := NewWeighted(5)
	if err := s.Acquire(bg, 3); err != nil {
		t.Fatal(err)
	}
	if !s.TryAcquire(2) || s.TryAcquire(1) {
		t.Fatal("TryAcquire must respect capacity")
	}
	s.Release(5)
	if !s.TryAcquire(5) {
		t.Fatal("everything must be free after Release")
	}
}

func TestValidation(t *testing.T) {
	s := NewWeighted(3)
	if err := s.Acquire(bg, 4); !errors.Is(err, ErrTooLarge) {
		t.Fatalf("err = %v", err)
	}
	if err := s.Acquire(bg, 0); !errors.Is(err, ErrInvalid) {
		t.Fatalf("err = %v", err)
	}
	if err := s.Acquire(bg, -1); !errors.Is(err, ErrInvalid) {
		t.Fatalf("err = %v", err)
	}
	if s.TryAcquire(0) || s.TryAcquire(4) {
		t.Fatal("invalid TryAcquire must fail")
	}
}

func TestReleaseTooMuchPanics(t *testing.T) {
	s := NewWeighted(3)
	s.TryAcquire(1)
	defer func() {
		if r := recover(); r != "semaphore: released more than held" {
			t.Fatalf("recover = %v", r)
		}
	}()
	s.Release(2)
}

func TestAcquireBlocksUntilRelease(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := NewWeighted(2)
		_ = s.Acquire(bg, 2)
		var got atomic.Bool
		go func() {
			if err := s.Acquire(bg, 1); err == nil {
				got.Store(true)
			}
		}()
		synctest.Wait()
		if got.Load() {
			t.Fatal("must wait")
		}
		s.Release(1)
		synctest.Wait()
		if !got.Load() {
			t.Fatal("must wake after Release")
		}
	})
}

func TestFIFOBigRequestIsNotOvertaken(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := NewWeighted(4)
		_ = s.Acquire(bg, 3) // свободно 1
		var order []string
		var mu sync.Mutex
		note := func(n string) { mu.Lock(); order = append(order, n); mu.Unlock() }
		go func() { _ = s.Acquire(bg, 4); note("big") }()
		synctest.Wait()
		go func() { _ = s.Acquire(bg, 1); note("small") }()
		synctest.Wait()
		mu.Lock()
		if len(order) != 0 {
			t.Fatalf("small request overtook the queue: %v", order)
		}
		mu.Unlock()
		if s.TryAcquire(1) {
			t.Fatal("TryAcquire must not jump the queue")
		}
		s.Release(3)
		synctest.Wait()
		mu.Lock()
		defer mu.Unlock()
		if len(order) != 1 || order[0] != "big" {
			t.Fatalf("order = %v", order)
		}
		mu.Unlock()
		s.Release(4)
		synctest.Wait()
		mu.Lock()
		if len(order) != 2 || order[1] != "small" {
			t.Fatalf("order = %v", order)
		}
	})
}

func TestCancelledWaiterLeavesQueueAndUnblocksNext(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := NewWeighted(4)
		_ = s.Acquire(bg, 3)
		ctx, cancel := context.WithCancel(bg)
		errc := make(chan error, 1)
		go func() { errc <- s.Acquire(ctx, 4) }()
		synctest.Wait()
		var small atomic.Bool
		go func() { _ = s.Acquire(bg, 1); small.Store(true) }()
		synctest.Wait()
		if small.Load() {
			t.Fatal("small must wait behind big")
		}
		cancel()
		synctest.Wait()
		if err := <-errc; !errors.Is(err, context.Canceled) {
			t.Fatalf("err = %v", err)
		}
		if !small.Load() {
			t.Fatal("next waiter must proceed after the head was cancelled")
		}
	})
}

func TestCancelledContextDoesNotLeakUnits(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := NewWeighted(2)
		_ = s.Acquire(bg, 2)
		ctx, cancel := context.WithTimeout(bg, time.Second)
		defer cancel()
		if err := s.Acquire(ctx, 1); !errors.Is(err, context.DeadlineExceeded) {
			t.Fatalf("err = %v", err)
		}
		s.Release(2)
		if !s.TryAcquire(2) {
			t.Fatal("units leaked after a cancelled Acquire")
		}
	})
}

func TestAlreadyCancelledContext(t *testing.T) {
	s := NewWeighted(5)
	ctx, cancel := context.WithCancel(bg)
	cancel()
	if err := s.Acquire(ctx, 1); !errors.Is(err, context.Canceled) {
		t.Fatalf("err = %v", err)
	}
	if !s.TryAcquire(5) {
		t.Fatal("nothing must be taken")
	}
}

func TestConcurrencyNeverExceedsCapacity(t *testing.T) {
	s := NewWeighted(10)
	var inFlight, peak atomic.Int64
	var wg sync.WaitGroup
	for g := 0; g < 30; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 100; i++ {
				w := int64(g%4 + 1)
				if err := s.Acquire(bg, w); err != nil {
					t.Error(err)
					return
				}
				cur := inFlight.Add(w)
				for {
					p := peak.Load()
					if cur <= p || peak.CompareAndSwap(p, cur) {
						break
					}
				}
				inFlight.Add(-w)
				s.Release(w)
			}
		}()
	}
	wg.Wait()
	if peak.Load() > 10 {
		t.Fatalf("peak = %d exceeds capacity", peak.Load())
	}
	if !s.TryAcquire(10) {
		t.Fatal("everything must be free at the end")
	}
}
