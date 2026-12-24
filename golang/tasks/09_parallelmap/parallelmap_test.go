package parallelmap

import (
	"context"
	"errors"
	"reflect"
	"runtime"
	"sync"
	"sync/atomic"
	"testing"
	"time"
)

func double(_ context.Context, v int) (int, error) { return v * 2, nil }

func TestMap_PreservesOrder(t *testing.T) {
	items := []int{1, 2, 3, 4, 5, 6, 7, 8}

	// Чем меньше число, тем дольше работает: порядок завершения обратный.
	got, err := Map(context.Background(), items, 8, func(_ context.Context, v int) (int, error) {
		time.Sleep(time.Duration(10-v) * 5 * time.Millisecond)
		return v * 10, nil
	})

	if err != nil || !reflect.DeepEqual(got, []int{10, 20, 30, 40, 50, 60, 70, 80}) {
		t.Fatalf("got %v, %v", got, err)
	}
}

func TestMap_EmptyAndInvalidWorkers(t *testing.T) {
	calls := 0
	fn := func(_ context.Context, v int) (int, error) { calls++; return v, nil }

	got, err := Map(context.Background(), []int{}, 4, fn)
	if err != nil || got == nil || len(got) != 0 {
		t.Fatalf("empty: got %#v, %v", got, err)
	}
	if _, err := Map(context.Background(), []int{1}, 0, fn); err == nil {
		t.Fatal("workers=0 must fail")
	}
	if calls != 0 {
		t.Fatalf("fn called %d times", calls)
	}
}

func TestMap_RespectsWorkerLimit(t *testing.T) {
	var running, peak atomic.Int32
	items := make([]int, 40)

	_, err := Map(context.Background(), items, 4, func(_ context.Context, _ int) (int, error) {
		cur := running.Add(1)
		for {
			p := peak.Load()
			if cur <= p || peak.CompareAndSwap(p, cur) {
				break
			}
		}
		time.Sleep(5 * time.Millisecond)
		running.Add(-1)
		return 0, nil
	})

	if err != nil {
		t.Fatal(err)
	}
	if peak.Load() > 4 {
		t.Fatalf("peak concurrency %d exceeds 4", peak.Load())
	}
	if peak.Load() < 2 {
		t.Fatalf("peak concurrency %d: work is not parallel", peak.Load())
	}
}

func TestMap_FirstErrorWinsAndCancelsOthers(t *testing.T) {
	boom := errors.New("boom")
	started := make(chan struct{})
	var canceled atomic.Int32

	got, err := Map(context.Background(), []int{0, 1, 2}, 3, func(ctx context.Context, v int) (int, error) {
		if v == 0 {
			<-started // дождаться, пока остальные займут горутины
			return 0, boom
		}
		if v == 1 {
			close(started)
		}
		<-ctx.Done() // остальные ждут отмены
		canceled.Add(1)
		return 0, ctx.Err()
	})

	if !errors.Is(err, boom) {
		t.Fatalf("err = %v, want boom (not context.Canceled)", err)
	}
	if got != nil {
		t.Fatalf("results must be nil on error, got %v", got)
	}
	if canceled.Load() != 2 {
		t.Fatalf("%d calls saw cancellation, want 2", canceled.Load())
	}
}

func TestMap_StopsStartingNewItemsAfterError(t *testing.T) {
	var calls atomic.Int32

	_, err := Map(context.Background(), make([]int, 100), 1, func(_ context.Context, _ int) (int, error) {
		calls.Add(1)
		return 0, errors.New("fail")
	})

	if err == nil {
		t.Fatal("expected error")
	}
	if calls.Load() > 2 {
		t.Fatalf("%d calls started after the first error", calls.Load())
	}
}

func TestMap_ParentCancellation(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	var calls atomic.Int32

	_, err := Map(ctx, make([]int, 50), 2, func(ctx context.Context, _ int) (int, error) {
		if calls.Add(1) == 2 {
			cancel()
		}
		<-ctx.Done()
		return 0, nil
	})

	if !errors.Is(err, context.Canceled) {
		t.Fatalf("err = %v, want context.Canceled", err)
	}
	if calls.Load() > 4 {
		t.Fatalf("%d calls started after cancellation", calls.Load())
	}
}

func TestMap_AlreadyCanceledContext(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	var calls atomic.Int32

	_, err := Map(ctx, []int{1, 2, 3}, 2, func(context.Context, int) (int, error) {
		calls.Add(1)
		return 0, nil
	})

	if !errors.Is(err, context.Canceled) {
		t.Fatalf("err = %v", err)
	}
	if calls.Load() > 1 {
		t.Fatalf("%d calls with an already canceled context", calls.Load())
	}
}

func TestMap_PanicBecomesError(t *testing.T) {
	_, err := Map(context.Background(), []int{1, 2, 3}, 3, func(_ context.Context, v int) (int, error) {
		if v == 2 {
			panic("oops")
		}
		return v, nil
	})

	var pe *PanicError
	if !errors.As(err, &pe) || pe.Value != "oops" {
		t.Fatalf("err = %v, want *PanicError{oops}", err)
	}
}

func TestMap_WaitsForAllWorkersBeforeReturning(t *testing.T) {
	var running atomic.Int32
	var mu sync.Mutex
	finishedAfterReturn := false
	returned := false

	_, err := Map(context.Background(), []int{0, 1, 2}, 3, func(ctx context.Context, v int) (int, error) {
		running.Add(1)
		defer running.Add(-1)
		if v == 0 {
			return 0, errors.New("fail fast")
		}
		<-ctx.Done()
		time.Sleep(30 * time.Millisecond) // «долгая очистка» после отмены
		mu.Lock()
		if returned {
			finishedAfterReturn = true
		}
		mu.Unlock()
		return 0, ctx.Err()
	})
	mu.Lock()
	returned = true
	mu.Unlock()

	if err == nil {
		t.Fatal("expected error")
	}
	if running.Load() != 0 {
		t.Fatalf("%d workers still running after Map returned", running.Load())
	}
	mu.Lock()
	defer mu.Unlock()
	if finishedAfterReturn {
		t.Fatal("a worker finished after Map had returned")
	}
}

func TestMap_NoGoroutineLeak(t *testing.T) {
	before := runtime.NumGoroutine()

	for i := 0; i < 20; i++ {
		_, _ = Map(context.Background(), make([]int, 30), 5, func(_ context.Context, v int) (int, error) {
			if v == 0 && i%2 == 0 {
				return 0, errors.New("x")
			}
			return v, nil
		})
	}

	deadline := time.Now().Add(2 * time.Second)
	for runtime.NumGoroutine() > before+2 && time.Now().Before(deadline) {
		time.Sleep(10 * time.Millisecond)
	}
	if after := runtime.NumGoroutine(); after > before+2 {
		t.Fatalf("goroutines: before=%d after=%d (leak)", before, after)
	}
}

func TestMap_DifferentTypes(t *testing.T) {
	got, err := Map(context.Background(), []string{"a", "bb", "ccc"}, 2, func(_ context.Context, s string) (int, error) {
		return len(s), nil
	})
	if err != nil || !reflect.DeepEqual(got, []int{1, 2, 3}) {
		t.Fatalf("got %v, %v", got, err)
	}
	_ = double
}
