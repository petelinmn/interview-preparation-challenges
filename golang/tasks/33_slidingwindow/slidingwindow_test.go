package slidingwindow

import (
	"math"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

// Время в synctest стартует с «круглого» момента, но выравниваем по границе корзины,
// чтобы тесты не зависели от смещения внутри корзины.
func align(width time.Duration) {
	time.Sleep(width - time.Duration(time.Now().UnixNano())%width)
}

func TestCountsAndExpires(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := NewCounter(10*time.Second, 10)
		align(time.Second)
		c.Add(3)
		c.Add(2)
		if c.Count() != 5 {
			t.Fatalf("Count = %d", c.Count())
		}
		time.Sleep(5 * time.Second)
		c.Add(1)
		if c.Count() != 6 {
			t.Fatalf("Count = %d", c.Count())
		}
		time.Sleep(5 * time.Second)
		if c.Count() != 1 {
			t.Fatalf("old events must expire, Count = %d", c.Count())
		}
		time.Sleep(10 * time.Second)
		if c.Count() != 0 {
			t.Fatalf("Count = %d, want 0", c.Count())
		}
	})
}

func TestLongPauseClearsEverythingEvenWithSameBucketIndex(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := NewCounter(4*time.Second, 4)
		align(time.Second)
		c.Add(7)
		time.Sleep(4 * time.Second) // тот же индекс корзины, другой номер
		if c.Count() != 0 {
			t.Fatalf("stale bucket leaked: %d", c.Count())
		}
		c.Add(1)
		if c.Count() != 1 {
			t.Fatalf("Count = %d", c.Count())
		}
	})
}

func TestSingleBucket(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := NewCounter(time.Second, 0)
		align(time.Second)
		c.Add(2)
		time.Sleep(500 * time.Millisecond)
		if c.Count() != 2 {
			t.Fatalf("Count = %d", c.Count())
		}
		time.Sleep(time.Second)
		if c.Count() != 0 {
			t.Fatalf("Count = %d", c.Count())
		}
	})
}

func TestInvalidWindowPanics(t *testing.T) {
	defer func() {
		if r := recover(); r != "invalid window" {
			t.Fatalf("recover = %v", r)
		}
	}()
	NewCounter(0, 5)
}

func TestRate(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := NewCounter(10*time.Second, 10)
		align(time.Second)
		c.Add(50)
		if r := c.Rate(); math.Abs(r-5) > 1e-9 {
			t.Fatalf("Rate = %v", r)
		}
	})
}

func TestLimiterAllowsUpToLimitThenRecovers(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := NewLimiter(3, 10*time.Second, 10)
		align(time.Second)
		for i := 0; i < 3; i++ {
			if !l.Allow() {
				t.Fatalf("request %d must pass", i)
			}
		}
		if l.Allow() {
			t.Fatal("4th request must be rejected")
		}
		time.Sleep(9 * time.Second)
		if l.Allow() {
			t.Fatal("still inside the window")
		}
		time.Sleep(2 * time.Second)
		if !l.Allow() {
			t.Fatal("window passed, must be allowed")
		}
	})
}

func TestRejectedRequestsAreNotCounted(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		l := NewLimiter(1, 5*time.Second, 5)
		align(time.Second)
		l.Allow()
		for i := 0; i < 100; i++ {
			l.Allow()
		}
		time.Sleep(5 * time.Second)
		if !l.Allow() {
			t.Fatal("rejected requests must not extend the block")
		}
	})
}

func TestLimiterIsAtomicUnderConcurrency(t *testing.T) {
	l := NewLimiter(100, time.Hour, 4)
	var allowed atomic.Int32
	var wg sync.WaitGroup
	for g := 0; g < 20; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 50; i++ {
				if l.Allow() {
					allowed.Add(1)
				}
			}
		}()
	}
	wg.Wait()
	if allowed.Load() != 100 {
		t.Fatalf("allowed = %d, want exactly 100", allowed.Load())
	}
}

func TestMemoryDoesNotGrowWithEvents(t *testing.T) {
	c := NewCounter(time.Minute, 6)
	for i := 0; i < 100000; i++ {
		c.Add(1)
	}
	if len(c.buckets) != 6 {
		t.Fatalf("buckets = %d", len(c.buckets))
	}
	if c.Count() != 100000 {
		t.Fatalf("Count = %d", c.Count())
	}
}
