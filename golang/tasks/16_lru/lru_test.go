package lru

import (
	"fmt"
	"reflect"
	"sync"
	"testing"
)

func mustNew[K comparable, V any](t *testing.T, capacity int, onEvict func(K, V)) *Cache[K, V] {
	t.Helper()
	c, err := New(capacity, onEvict)
	if err != nil {
		t.Fatal(err)
	}
	return c
}

func TestNew_InvalidCapacity(t *testing.T) {
	for _, capacity := range []int{0, -1} {
		if _, err := New[string, int](capacity, nil); err == nil {
			t.Fatalf("capacity %d must fail", capacity)
		}
	}
}

func TestPutGet(t *testing.T) {
	c := mustNew[string, int](t, 3, nil)
	c.Put("a", 1)
	c.Put("b", 2)

	if v, ok := c.Get("a"); !ok || v != 1 {
		t.Fatalf("a = %d, %v", v, ok)
	}
	if v, ok := c.Get("zzz"); ok || v != 0 {
		t.Fatalf("missing = %d, %v", v, ok)
	}
	if c.Len() != 2 {
		t.Fatalf("Len = %d", c.Len())
	}
}

func TestEvictsLeastRecentlyUsed(t *testing.T) {
	c := mustNew[string, int](t, 3, nil)
	c.Put("a", 1)
	c.Put("b", 2)
	c.Put("c", 3)

	c.Put("d", 4)

	if _, ok := c.Peek("a"); ok {
		t.Fatal("a (the oldest) must be evicted")
	}
	if !reflect.DeepEqual(c.Keys(), []string{"d", "c", "b"}) {
		t.Fatalf("keys = %v", c.Keys())
	}
}

func TestGetRefreshesRecency(t *testing.T) {
	c := mustNew[string, int](t, 3, nil)
	c.Put("a", 1)
	c.Put("b", 2)
	c.Put("c", 3)

	c.Get("a") // теперь самый давний — b
	c.Put("d", 4)

	if _, ok := c.Peek("b"); ok {
		t.Fatal("b must be evicted after a was refreshed")
	}
	if _, ok := c.Peek("a"); !ok {
		t.Fatal("a was used recently and must stay")
	}
}

func TestPeekDoesNotRefresh(t *testing.T) {
	c := mustNew[string, int](t, 2, nil)
	c.Put("a", 1)
	c.Put("b", 2)

	c.Peek("a")
	c.Put("c", 3)

	if _, ok := c.Peek("a"); ok {
		t.Fatal("Peek must not change recency: a must be evicted")
	}
}

func TestPutExistingKeyUpdatesWithoutEviction(t *testing.T) {
	evicted := 0
	c := mustNew(t, 2, func(string, int) { evicted++ })
	c.Put("a", 1)
	c.Put("b", 2)

	c.Put("a", 10)

	if evicted != 0 || c.Len() != 2 {
		t.Fatalf("evicted=%d len=%d: updating a key must not evict", evicted, c.Len())
	}
	if v, _ := c.Get("a"); v != 10 {
		t.Fatalf("a = %d", v)
	}
	if !reflect.DeepEqual(c.Keys(), []string{"a", "b"}) {
		t.Fatalf("keys = %v (a must become the freshest)", c.Keys())
	}
}

func TestRemove(t *testing.T) {
	evicted := 0
	c := mustNew(t, 3, func(string, int) { evicted++ })
	c.Put("a", 1)
	c.Put("b", 2)

	if !c.Remove("a") || c.Remove("a") || c.Remove("nope") {
		t.Fatal("Remove must report whether the key existed")
	}
	if c.Len() != 1 || evicted != 0 {
		t.Fatalf("len=%d evicted=%d: Remove is not an eviction", c.Len(), evicted)
	}
}

func TestCapacityOne(t *testing.T) {
	c := mustNew[int, string](t, 1, nil)
	c.Put(1, "a")
	c.Put(2, "b")

	if _, ok := c.Peek(1); ok {
		t.Fatal("1 must be evicted")
	}
	if v, ok := c.Get(2); !ok || v != "b" {
		t.Fatalf("2 = %q, %v", v, ok)
	}
}

func TestOnEvictReceivesEvictedPair(t *testing.T) {
	var got [][2]any
	c := mustNew(t, 2, func(k string, v int) { got = append(got, [2]any{k, v}) })

	c.Put("a", 1)
	c.Put("b", 2)
	c.Put("c", 3)
	c.Put("d", 4)

	want := [][2]any{{"a", 1}, {"b", 2}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("evicted %v, want %v", got, want)
	}
}

func TestOnEvictCanCallBackIntoCache(t *testing.T) {
	var c *Cache[int, int]
	seenLen := -1
	c = mustNew(t, 1, func(int, int) { seenLen = c.Len() })

	done := make(chan struct{})
	go func() {
		c.Put(1, 1)
		c.Put(2, 2) // вытеснение: колбэк зовёт c.Len()
		close(done)
	}()
	<-done

	if seenLen != 1 {
		t.Fatalf("seenLen = %d, want 1", seenLen)
	}
}

func TestKeysIsACopy(t *testing.T) {
	c := mustNew[string, int](t, 3, nil)
	c.Put("a", 1)
	keys := c.Keys()
	keys[0] = "hacked"
	if c.Keys()[0] != "a" {
		t.Fatal("Keys must return a copy")
	}
}

func TestConcurrentUse(t *testing.T) {
	c := mustNew[int, int](t, 50, nil)
	var wg sync.WaitGroup
	for g := 0; g < 16; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 2000; i++ {
				k := (g*7 + i) % 120
				c.Put(k, i)
				c.Get(k)
				c.Peek(k + 1)
				if i%10 == 0 {
					c.Remove(k + 2)
				}
			}
		}()
	}
	wg.Wait()

	if c.Len() > 50 {
		t.Fatalf("Len = %d exceeds the capacity", c.Len())
	}
	if len(c.Keys()) != c.Len() {
		t.Fatal(fmt.Sprintf("Keys=%d Len=%d", len(c.Keys()), c.Len()))
	}
}
