package pipeline

import (
	"context"
	"errors"
	"reflect"
	"testing"
	"testing/synctest"
	"time"
)

func double(x int) (int, error) { return x * 2, nil }

func TestGenerateSendsInOrderAndCloses(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var got []int
		for v := range Generate(context.Background(), 1, 2, 3) {
			got = append(got, v)
		}
		if !reflect.DeepEqual(got, []int{1, 2, 3}) {
			t.Fatalf("got %v", got)
		}
	})
}

func TestGenerateStopsOnCancel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		ch := Generate(ctx, 1, 2, 3, 4, 5)
		<-ch
		cancel()
		synctest.Wait()
		for range ch {
		}
	})
}

func TestMapProcessesEverythingWithIndexes(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		results := Map(ctx, Generate(ctx, 10, 20, 30, 40), 3, double)
		seen := map[int]int{}
		for r := range results {
			if r.Err != nil {
				t.Fatal(r.Err)
			}
			seen[r.Index] = r.Value
		}
		want := map[int]int{0: 20, 1: 40, 2: 60, 3: 80}
		if !reflect.DeepEqual(seen, want) {
			t.Fatalf("got %v, want %v", seen, want)
		}
	})
}

func TestMapIsParallel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		start := time.Now()
		slow := func(x int) (int, error) { time.Sleep(time.Second); return x, nil }
		for range Map(ctx, Generate(ctx, 1, 2, 3, 4), 4, slow) {
		}
		if d := time.Since(start); d != time.Second {
			t.Fatalf("took %v, want 1s with 4 workers", d)
		}
	})
}

func TestMapLimitsParallelism(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		start := time.Now()
		slow := func(x int) (int, error) { time.Sleep(time.Second); return x, nil }
		for range Map(ctx, Generate(ctx, 1, 2, 3, 4), 2, slow) {
		}
		if d := time.Since(start); d != 2*time.Second {
			t.Fatalf("took %v, want 2s with 2 workers", d)
		}
	})
}

func TestOrderedRestoresOrder(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		fn := func(x int) (int, error) { time.Sleep(time.Duration(10-x) * time.Second); return x, nil }
		out, err := Collect(ctx, Ordered(ctx, Map(ctx, Generate(ctx, 1, 2, 3, 4, 5), 5, fn)))
		if err != nil || !reflect.DeepEqual(out, []int{1, 2, 3, 4, 5}) {
			t.Fatalf("got %v, %v", out, err)
		}
	})
}

func TestOrderedFlushesAfterGap(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		in := make(chan Result[string])
		go func() {
			defer close(in)
			in <- Result[string]{Value: "c", Index: 2}
			in <- Result[string]{Value: "a", Index: 0}
			in <- Result[string]{Value: "e", Index: 4}
		}()
		var got []string
		for r := range Ordered(ctx, in) {
			got = append(got, r.Value)
		}
		if !reflect.DeepEqual(got, []string{"a", "c", "e"}) {
			t.Fatalf("got %v", got)
		}
	})
}

func TestCollectReturnsFirstError(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		boom := errors.New("boom")
		fn := func(x int) (int, error) {
			if x == 3 {
				return 0, boom
			}
			return x, nil
		}
		_, err := Collect(ctx, Ordered(ctx, Map(ctx, Generate(ctx, 1, 2, 3, 4, 5, 6), 2, fn)))
		if !errors.Is(err, boom) {
			t.Fatalf("err = %v", err)
		}
	})
}

func TestNoGoroutineLeakAfterErrorAndCancel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		fn := func(x int) (int, error) {
			if x == 2 {
				return 0, errors.New("bad")
			}
			return x, nil
		}
		_, _ = Collect(ctx, Map(ctx, Generate(ctx, 1, 2, 3, 4, 5, 6, 7, 8), 3, fn))
		cancel()
		// synctest.Test сам проверит, что все горутины завершились
	})
}

func TestCollectHonorsCancellation(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		block := make(chan Result[int])
		go func() {
			time.Sleep(time.Second)
			cancel()
		}()
		_, err := Collect(ctx, block)
		if !errors.Is(err, context.Canceled) {
			t.Fatalf("err = %v", err)
		}
	})
}

func TestWorkersBelowOneBecomeOne(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		ctx := context.Background()
		out, err := Collect(ctx, Ordered(ctx, Map(ctx, Generate(ctx, 1, 2), 0, double)))
		if err != nil || !reflect.DeepEqual(out, []int{2, 4}) {
			t.Fatalf("got %v, %v", out, err)
		}
	})
}
