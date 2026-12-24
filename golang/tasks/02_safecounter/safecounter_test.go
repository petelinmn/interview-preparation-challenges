package safecounter

import (
	"fmt"
	"sync"
	"testing"
)

func TestCounter_ZeroValueIsReady(t *testing.T) {
	var c Counter
	if got := c.Get("x"); got != 0 {
		t.Fatalf("Get on empty = %d", got)
	}
	if got := c.Len(); got != 0 {
		t.Fatalf("Len on empty = %d", got)
	}
	if got := c.Inc("x"); got != 1 {
		t.Fatalf("Inc = %d, want 1", got)
	}
}

func TestCounter_AddReturnsNewValue(t *testing.T) {
	var c Counter
	c.Add("a", 5)
	if got := c.Add("a", -2); got != 3 {
		t.Fatalf("Add = %d, want 3", got)
	}
	if got := c.Get("a"); got != 3 {
		t.Fatalf("Get = %d, want 3", got)
	}
}

func TestCounter_KeysAreIndependent(t *testing.T) {
	var c Counter
	c.Inc("a")
	c.Inc("a")
	c.Inc("b")
	if c.Get("a") != 2 || c.Get("b") != 1 || c.Get("zzz") != 0 {
		t.Fatalf("snapshot = %v", c.Snapshot())
	}
	if c.Len() != 2 {
		t.Fatalf("Len = %d, want 2", c.Len())
	}
}

func TestCounter_SnapshotIsACopy(t *testing.T) {
	var c Counter
	c.Add("a", 1)

	snap := c.Snapshot()
	snap["a"] = 100
	snap["new"] = 1
	c.Inc("a")

	if c.Get("a") != 2 || c.Len() != 1 {
		t.Fatalf("mutating snapshot changed the counter: %v", c.Snapshot())
	}
	if snap["a"] != 100 {
		t.Fatalf("later Inc leaked into the earlier snapshot: %v", snap)
	}
}

func TestCounter_EmptySnapshotIsNotNil(t *testing.T) {
	var c Counter
	snap := c.Snapshot()
	if snap == nil {
		t.Fatal("Snapshot of empty counter is nil")
	}
	snap["x"] = 1 // запись в nil-карту вызвала бы панику
}

func TestCounter_Reset(t *testing.T) {
	var c Counter
	c.Add("a", 3)
	c.Add("b", 1)
	c.Reset("a")
	c.Reset("missing") // не паникует

	if c.Get("a") != 0 || c.Len() != 1 {
		t.Fatalf("after reset: %v", c.Snapshot())
	}
}

func TestCounter_ConcurrentIncrements(t *testing.T) {
	var c Counter
	const goroutines, perGoroutine = 64, 2000

	var wg sync.WaitGroup
	for g := 0; g < goroutines; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < perGoroutine; i++ {
				c.Inc("shared")
				c.Inc(fmt.Sprintf("own-%d", i%4))
			}
		}()
	}
	wg.Wait()

	if got := c.Get("shared"); got != goroutines*perGoroutine {
		t.Fatalf("shared = %d, want %d (lost updates)", got, goroutines*perGoroutine)
	}
	total := 0
	for i := 0; i < 4; i++ {
		total += c.Get(fmt.Sprintf("own-%d", i))
	}
	if total != goroutines*perGoroutine {
		t.Fatalf("sum of own-* = %d, want %d", total, goroutines*perGoroutine)
	}
}

func TestCounter_ConcurrentSnapshotsAndWrites(t *testing.T) {
	var c Counter
	var wg sync.WaitGroup
	for g := 0; g < 8; g++ {
		wg.Add(2)
		go func() {
			defer wg.Done()
			for i := 0; i < 1000; i++ {
				c.Inc("k")
			}
		}()
		go func() {
			defer wg.Done()
			for i := 0; i < 1000; i++ {
				_ = c.Snapshot()
				_ = c.Len()
			}
		}()
	}
	wg.Wait()
	if c.Get("k") != 8000 {
		t.Fatalf("k = %d, want 8000", c.Get("k"))
	}
}
