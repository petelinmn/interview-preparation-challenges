package ttlcache

import (
	"errors"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

func TestSetGetExpiry(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](10*time.Second, 0)
		c.Set("a", 1)
		time.Sleep(9 * time.Second)
		if v, ok := c.Get("a"); !ok || v != 1 {
			t.Fatalf("expected live entry, got %v %v", v, ok)
		}
		time.Sleep(time.Second)
		if _, ok := c.Get("a"); ok {
			t.Fatal("entry must be expired")
		}
	})
}

func TestPerEntryTTLAndNoExpiry(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](0, 0)
		c.Set("forever", 1)
		c.SetTTL("short", 2, time.Second)
		time.Sleep(time.Hour)
		if _, ok := c.Get("forever"); !ok {
			t.Fatal("entry without ttl must stay")
		}
		if _, ok := c.Get("short"); ok {
			t.Fatal("short entry must be gone")
		}
	})
}

func TestOverwriteRefreshesLifetime(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](10*time.Second, 0)
		c.Set("a", 1)
		time.Sleep(8 * time.Second)
		c.Set("a", 2)
		time.Sleep(8 * time.Second)
		if v, ok := c.Get("a"); !ok || v != 2 {
			t.Fatalf("got %v %v", v, ok)
		}
	})
}

func TestLenAndPurge(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[int, int](time.Second, 0)
		for i := 0; i < 3; i++ {
			c.Set(i, i)
		}
		c.SetTTL(99, 99, time.Hour)
		time.Sleep(2 * time.Second)
		if c.Len() != 1 {
			t.Fatalf("Len = %d, want 1", c.Len())
		}
		if n := c.Purge(); n != 3 {
			t.Fatalf("Purge = %d, want 3", n)
		}
		if n := c.Purge(); n != 0 {
			t.Fatalf("second Purge = %d", n)
		}
	})
}

func TestMaxSizeEvictsSoonestExpiring(t *testing.T) {
	c := New[string, int](0, 2)
	c.SetTTL("a", 1, 5*time.Second)
	c.SetTTL("b", 2, 50*time.Second)
	c.SetTTL("c", 3, 20*time.Second)
	if _, ok := c.Get("a"); ok {
		t.Fatal("a must be evicted")
	}
	if _, ok := c.Get("b"); !ok {
		t.Fatal("b must stay")
	}
	if _, ok := c.Get("c"); !ok {
		t.Fatal("c must stay")
	}
}

func TestMaxSizePrefersExpiredAndOverwriteDoesNotEvict(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](0, 2)
		c.SetTTL("old", 1, time.Second)
		c.SetTTL("keep", 2, time.Hour)
		time.Sleep(2 * time.Second)
		c.Set("new", 3)
		if _, ok := c.Get("keep"); !ok {
			t.Fatal("expired entry must be dropped first")
		}
		c.Set("new", 4)
		if _, ok := c.Get("keep"); !ok {
			t.Fatal("overwrite must not evict")
		}
	})
}

func TestGetOrLoadCachesAndSkipsLoad(t *testing.T) {
	c := New[string, int](time.Minute, 0)
	calls := 0
	load := func() (int, error) { calls++; return 7, nil }
	for i := 0; i < 3; i++ {
		if v, err := c.GetOrLoad("k", load); err != nil || v != 7 {
			t.Fatalf("got %v %v", v, err)
		}
	}
	if calls != 1 {
		t.Fatalf("load called %d times", calls)
	}
}

func TestGetOrLoadErrorIsNotCached(t *testing.T) {
	c := New[string, int](time.Minute, 0)
	boom := errors.New("boom")
	if _, err := c.GetOrLoad("k", func() (int, error) { return 0, boom }); !errors.Is(err, boom) {
		t.Fatalf("err = %v", err)
	}
	if v, err := c.GetOrLoad("k", func() (int, error) { return 5, nil }); err != nil || v != 5 {
		t.Fatalf("retry got %v %v", v, err)
	}
}

func TestGetOrLoadSingleFlight(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](time.Minute, 0)
		var calls atomic.Int32
		var wg sync.WaitGroup
		for i := 0; i < 20; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				v, err := c.GetOrLoad("k", func() (int, error) {
					calls.Add(1)
					time.Sleep(time.Second)
					return 42, nil
				})
				if err != nil || v != 42 {
					t.Errorf("got %v %v", v, err)
				}
			}()
		}
		wg.Wait()
		if calls.Load() != 1 {
			t.Fatalf("load ran %d times, want 1", calls.Load())
		}
	})
}

func TestGetOrLoadErrorGoesToAllWaiters(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[string, int](time.Minute, 0)
		boom := errors.New("boom")
		var wg sync.WaitGroup
		for i := 0; i < 5; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				if _, err := c.GetOrLoad("k", func() (int, error) {
					time.Sleep(time.Second)
					return 0, boom
				}); !errors.Is(err, boom) {
					t.Errorf("err = %v", err)
				}
			}()
		}
		wg.Wait()
	})
}

func TestDifferentKeysLoadInParallel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		c := New[int, int](time.Minute, 0)
		start := time.Now()
		var wg sync.WaitGroup
		for i := 0; i < 5; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				_, _ = c.GetOrLoad(i, func() (int, error) { time.Sleep(time.Second); return i, nil })
			}()
		}
		wg.Wait()
		if d := time.Since(start); d != time.Second {
			t.Fatalf("loads were serialized: %v", d)
		}
	})
}

func TestConcurrentUse(t *testing.T) {
	c := New[int, int](time.Minute, 50)
	var wg sync.WaitGroup
	for g := 0; g < 8; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 500; i++ {
				c.Set(i%100, i)
				c.Get(i % 100)
				c.Len()
			}
		}()
	}
	wg.Wait()
	if c.Len() > 50 {
		t.Fatalf("Len = %d exceeds maxSize", c.Len())
	}
}
