package singleflight

import (
	"context"
	"errors"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

type result struct {
	val    int
	shared bool
	err    error
}

func TestDo_SingleCaller(t *testing.T) {
	var g Group[int]

	v, shared, err := g.Do(context.Background(), "k", func() (int, error) { return 42, nil })

	if v != 42 || shared || err != nil {
		t.Fatalf("v=%d shared=%v err=%v", v, shared, err)
	}
	if g.InFlight() != 0 {
		t.Fatalf("InFlight = %d", g.InFlight())
	}
}

func TestDo_ConcurrentCallsRunFnOnce(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		var calls atomic.Int32
		release := make(chan struct{})
		results := make([]result, 10)
		var wg sync.WaitGroup

		for i := range results {
			wg.Add(1)
			go func() {
				defer wg.Done()
				v, shared, err := g.Do(context.Background(), "k", func() (int, error) {
					calls.Add(1)
					<-release
					return 7, nil
				})
				results[i] = result{v, shared, err}
			}()
		}
		synctest.Wait() // все десять вызвали Do и ждут
		if g.InFlight() != 1 {
			t.Fatalf("InFlight = %d, want 1", g.InFlight())
		}
		close(release)
		wg.Wait()

		if calls.Load() != 1 {
			t.Fatalf("fn ran %d times, want 1", calls.Load())
		}
		for i, r := range results {
			if r.val != 7 || r.err != nil || !r.shared {
				t.Fatalf("caller %d: %+v (shared must be true for all)", i, r)
			}
		}
	})
}

func TestDo_ErrorIsSharedToo(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[string]
		boom := errors.New("db down")
		release := make(chan struct{})
		var wg sync.WaitGroup
		errs := make([]error, 5)

		for i := range errs {
			wg.Add(1)
			go func() {
				defer wg.Done()
				_, _, errs[i] = g.Do(context.Background(), "k", func() (string, error) {
					<-release
					return "", boom
				})
			}()
		}
		synctest.Wait()
		close(release)
		wg.Wait()

		for i, err := range errs {
			if !errors.Is(err, boom) {
				t.Fatalf("caller %d: err = %v", i, err)
			}
		}
	})
}

func TestDo_NextCallAfterCompletionRunsAgain(t *testing.T) {
	var g Group[int]
	calls := 0
	fn := func() (int, error) { calls++; return calls, nil }

	a, _, _ := g.Do(context.Background(), "k", fn)
	b, _, _ := g.Do(context.Background(), "k", fn)

	if a != 1 || b != 2 || calls != 2 {
		t.Fatalf("a=%d b=%d calls=%d: results must not be cached", a, b, calls)
	}
}

func TestDo_DifferentKeysRunInParallel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		var started atomic.Int32
		release := make(chan struct{})
		var wg sync.WaitGroup

		for _, key := range []string{"a", "b", "c"} {
			wg.Add(1)
			go func() {
				defer wg.Done()
				_, _, _ = g.Do(context.Background(), key, func() (int, error) {
					started.Add(1)
					<-release
					return 0, nil
				})
			}()
		}
		synctest.Wait()

		if started.Load() != 3 || g.InFlight() != 3 {
			t.Fatalf("started=%d inflight=%d: keys must not block each other", started.Load(), g.InFlight())
		}
		close(release)
		wg.Wait()
	})
}

func TestDo_CancelOfOneCallerDoesNotAffectOthers(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		release := make(chan struct{})
		slow := func() (int, error) { <-release; return 5, nil }
		var wg sync.WaitGroup

		leaderCtx, cancelLeader := context.WithCancel(context.Background())
		var leaderErr error
		wg.Add(1)
		go func() {
			defer wg.Done()
			_, _, leaderErr = g.Do(leaderCtx, "k", slow)
		}()
		synctest.Wait()

		var other result
		wg.Add(1)
		go func() {
			defer wg.Done()
			v, shared, err := g.Do(context.Background(), "k", slow)
			other = result{v, shared, err}
		}()
		synctest.Wait()

		cancelLeader() // отменяем того, кто запустил fn
		synctest.Wait()
		if !errors.Is(leaderErr, context.Canceled) {
			t.Fatalf("leader err = %v, want Canceled", leaderErr)
		}
		if g.InFlight() != 1 {
			t.Fatal("fn must keep running for the remaining caller")
		}

		close(release)
		wg.Wait()
		if other.val != 5 || other.err != nil {
			t.Fatalf("other caller: %+v", other)
		}
	})
}

func TestDo_AlreadyCanceledContextReturnsPromptly(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		ctx, cancel := context.WithCancel(context.Background())
		cancel()
		release := make(chan struct{})

		_, _, err := g.Do(ctx, "k", func() (int, error) { <-release; return 1, nil })

		if !errors.Is(err, context.Canceled) {
			t.Fatalf("err = %v", err)
		}
		close(release)
	})
}

func TestDo_PanicBecomesErrorForEveryone(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		release := make(chan struct{})
		var wg sync.WaitGroup
		errs := make([]error, 3)

		for i := range errs {
			wg.Add(1)
			go func() {
				defer wg.Done()
				_, _, errs[i] = g.Do(context.Background(), "k", func() (int, error) {
					<-release
					panic("kaboom")
				})
			}()
		}
		synctest.Wait()
		close(release)
		wg.Wait()

		for i, err := range errs {
			var pe *PanicError
			if !errors.As(err, &pe) || pe.Value != "kaboom" {
				t.Fatalf("caller %d: err = %v, want *PanicError", i, err)
			}
		}
		if g.InFlight() != 0 {
			t.Fatalf("InFlight = %d after panic", g.InFlight())
		}
		// Группа остаётся рабочей.
		if v, _, err := g.Do(context.Background(), "k", func() (int, error) { return 9, nil }); v != 9 || err != nil {
			t.Fatalf("group broken after panic: %d, %v", v, err)
		}
	})
}

func TestDo_LateJoinerGetsNewCallNotStaleResult(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var g Group[int]
		var calls atomic.Int32
		fn := func() (int, error) {
			n := int(calls.Add(1))
			time.Sleep(time.Second)
			return n, nil
		}

		first, _, _ := g.Do(context.Background(), "k", fn)
		second, _, _ := g.Do(context.Background(), "k", fn)

		if first != 1 || second != 2 {
			t.Fatalf("first=%d second=%d", first, second)
		}
	})
}
