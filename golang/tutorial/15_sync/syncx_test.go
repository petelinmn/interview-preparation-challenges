package syncx

import (
	"errors"
	"sync"
	"sync/atomic"
	"testing"
	"time"
)

func TestSafeMap(t *testing.T) {
	var m SafeMap[int, string] // нулевое значение должно работать
	if _, ok := m.Get(1); ok || m.Len() != 0 {
		t.Fatal("empty map misbehaves")
	}
	m.Delete(1) // не паникует на пустой карте

	var wg sync.WaitGroup
	for i := 0; i < 100; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			m.Set(i, "v")
			m.Get(i)
			m.Len()
		}()
	}
	wg.Wait()
	if m.Len() != 100 {
		t.Fatalf("Len = %d, want 100", m.Len())
	}
	m.Delete(5)
	if _, ok := m.Get(5); ok || m.Len() != 99 {
		t.Fatal("Delete failed")
	}
}

func TestCounter(t *testing.T) {
	var c Counter
	var wg sync.WaitGroup
	for g := 0; g < 50; g++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := 0; i < 2000; i++ {
				c.Inc()
			}
		}()
	}
	wg.Wait()
	if c.Value() != 100000 {
		t.Fatalf("Value = %d, want 100000 (updates were lost)", c.Value())
	}
	if c.Add(-5) != 99995 || c.Value() != 99995 {
		t.Fatal("Add wrong")
	}
}

func TestLazy(t *testing.T) {
	var calls atomic.Int32
	l := NewLazy(func() int {
		calls.Add(1)
		time.Sleep(10 * time.Millisecond) // дать другим горутинам прийти
		return 42
	})
	var wg sync.WaitGroup
	for i := 0; i < 20; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			if l.Get() != 42 {
				t.Error("wrong value")
			}
		}()
	}
	wg.Wait()
	if calls.Load() != 1 {
		t.Fatalf("f called %d times, want 1", calls.Load())
	}
}

func TestTransfer(t *testing.T) {
	a, b := NewAccount(1, 100), NewAccount(2, 50)
	if err := Transfer(a, b, 30); err != nil || a.Balance() != 70 || b.Balance() != 80 {
		t.Fatalf("transfer: %v %d %d", err, a.Balance(), b.Balance())
	}
	if err := Transfer(a, b, 71); !errors.Is(err, ErrInsufficientFunds) || a.Balance() != 70 {
		t.Fatalf("overdraft: %v %d", err, a.Balance())
	}
	if err := Transfer(a, a, 1000); err != nil || a.Balance() != 70 {
		t.Fatalf("self transfer: %v %d", err, a.Balance())
	}
}

func TestTransferNoDeadlockAndConservesMoney(t *testing.T) {
	a, b := NewAccount(1, 1000), NewAccount(2, 1000)
	done := make(chan struct{})
	go func() {
		defer close(done)
		var wg sync.WaitGroup
		for g := 0; g < 8; g++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				for i := 0; i < 2000; i++ {
					if g%2 == 0 {
						_ = Transfer(a, b, 1)
					} else {
						_ = Transfer(b, a, 1)
					}
				}
			}()
		}
		wg.Wait()
	}()
	select {
	case <-done:
	case <-time.After(10 * time.Second):
		t.Fatal("deadlock: opposite transfers must not block each other")
	}
	if a.Balance()+b.Balance() != 2000 {
		t.Fatalf("money not conserved: %d + %d", a.Balance(), b.Balance())
	}
}
