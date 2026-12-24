package debounce

import (
	"reflect"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

func TestDebounceCollapsesBursts(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		d := NewDebouncer(100*time.Millisecond, func() { calls.Add(1) })
		for i := 0; i < 5; i++ {
			d.Trigger()
			time.Sleep(50 * time.Millisecond)
		}
		synctest.Wait()
		if calls.Load() != 0 {
			t.Fatalf("fn ran during a burst: %d", calls.Load())
		}
		time.Sleep(100 * time.Millisecond)
		synctest.Wait()
		if calls.Load() != 1 {
			t.Fatalf("calls = %d, want 1", calls.Load())
		}
	})
}

func TestDebounceSeparateBurstsCallSeparately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		d := NewDebouncer(time.Second, func() { calls.Add(1) })
		d.Trigger()
		time.Sleep(2 * time.Second)
		synctest.Wait()
		d.Trigger()
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if calls.Load() != 2 {
			t.Fatalf("calls = %d, want 2", calls.Load())
		}
	})
}

func TestDebounceCancelFlushStop(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		d := NewDebouncer(time.Second, func() { calls.Add(1) })
		d.Trigger()
		d.Cancel()
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if calls.Load() != 0 {
			t.Fatal("cancelled call must not run")
		}
		d.Flush()
		if calls.Load() != 0 {
			t.Fatal("flush without pending must do nothing")
		}
		d.Trigger()
		d.Flush()
		if calls.Load() != 1 {
			t.Fatal("flush must call synchronously")
		}
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if calls.Load() != 1 {
			t.Fatal("flushed call must not run twice")
		}
		d.Stop()
		d.Trigger()
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if calls.Load() != 1 {
			t.Fatal("stopped debouncer must ignore triggers")
		}
	})
}

func TestThrottleLeadingAndSingleTrailing(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		th := NewThrottler(time.Second, func() { calls.Add(1) })
		th.Trigger()
		if calls.Load() != 1 {
			t.Fatal("first trigger must run immediately")
		}
		for i := 0; i < 10; i++ {
			th.Trigger()
			time.Sleep(50 * time.Millisecond)
		}
		if calls.Load() != 1 {
			t.Fatalf("calls inside interval = %d", calls.Load())
		}
		time.Sleep(time.Second)
		synctest.Wait()
		if calls.Load() != 2 {
			t.Fatalf("calls = %d, want leading + one trailing", calls.Load())
		}
	})
}

func TestThrottleAfterQuietPeriodRunsImmediately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var calls atomic.Int32
		th := NewThrottler(time.Second, func() { calls.Add(1) })
		th.Trigger()
		time.Sleep(5 * time.Second)
		th.Trigger()
		if calls.Load() != 2 {
			t.Fatalf("calls = %d, want 2", calls.Load())
		}
	})
}

func TestThrottleTrailingFiresAtTheEndOfInterval(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var at []time.Duration
		start := time.Now()
		th := NewThrottler(time.Second, func() { at = append(at, time.Since(start)) })
		th.Trigger()
		time.Sleep(300 * time.Millisecond)
		th.Trigger()
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if !reflect.DeepEqual(at, []time.Duration{0, time.Second}) {
			t.Fatalf("calls at %v", at)
		}
	})
}

func TestBatcherFlushesBySize(t *testing.T) {
	var batches [][]int
	b := NewBatcher(time.Hour, 3, func(items []int) { batches = append(batches, items) })
	for i := 1; i <= 7; i++ {
		b.Add(i)
	}
	if !reflect.DeepEqual(batches, [][]int{{1, 2, 3}, {4, 5, 6}}) {
		t.Fatalf("batches = %v", batches)
	}
	b.Close()
	if !reflect.DeepEqual(batches, [][]int{{1, 2, 3}, {4, 5, 6}, {7}}) {
		t.Fatalf("after close: %v", batches)
	}
}

func TestBatcherFlushesByTimeFromTheFirstItem(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var batches [][]string
		var times []time.Duration
		start := time.Now()
		b := NewBatcher(time.Second, 100, func(items []string) {
			batches = append(batches, items)
			times = append(times, time.Since(start))
		})
		b.Add("a")
		time.Sleep(600 * time.Millisecond)
		b.Add("b")
		time.Sleep(600 * time.Millisecond)
		synctest.Wait()
		if len(batches) != 1 || !reflect.DeepEqual(batches[0], []string{"a", "b"}) || times[0] != time.Second {
			t.Fatalf("batches = %v at %v", batches, times)
		}
		time.Sleep(5 * time.Second)
		synctest.Wait()
		if len(batches) != 1 {
			t.Fatal("empty batches must not be sent")
		}
	})
}

func TestBatcherCloseIsFinal(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var batches [][]int
		b := NewBatcher(time.Second, 10, func(items []int) { batches = append(batches, items) })
		b.Add(1)
		b.Close()
		b.Add(2)
		time.Sleep(5 * time.Second)
		synctest.Wait()
		if !reflect.DeepEqual(batches, [][]int{{1}}) {
			t.Fatalf("batches = %v", batches)
		}
		b.Close()
	})
}
