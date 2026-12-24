package batcher

import (
	"context"
	"errors"
	"reflect"
	"sync"
	"sync/atomic"
	"testing"
	"testing/synctest"
	"time"
)

type flushRecord struct {
	at    time.Duration
	items []int
}

// recorder запоминает вызовы Flush вместе с моментом (в фейковом времени).
type recorder struct {
	start time.Time
	mu    sync.Mutex
	calls []flushRecord
}

func newRecorder() *recorder { return &recorder{start: time.Now()} }

func (r *recorder) flush(batch []int) error {
	r.mu.Lock()
	defer r.mu.Unlock()
	r.calls = append(r.calls, flushRecord{time.Since(r.start), batch})
	return nil
}

func (r *recorder) snapshot() []flushRecord {
	r.mu.Lock()
	defer r.mu.Unlock()
	return append([]flushRecord(nil), r.calls...)
}

func newBatcher(t *testing.T, size int, wait time.Duration, flush func([]int) error) *Batcher[int] {
	t.Helper()
	b, err := New(Config[int]{MaxSize: size, MaxWait: wait, Flush: flush})
	if err != nil {
		t.Fatal(err)
	}
	return b
}

func add(t *testing.T, b *Batcher[int], items ...int) {
	t.Helper()
	for _, it := range items {
		if err := b.Add(context.Background(), it); err != nil {
			t.Fatalf("Add(%d): %v", it, err)
		}
	}
}

func TestNew_Validation(t *testing.T) {
	ok := func([]int) error { return nil }
	for name, cfg := range map[string]Config[int]{
		"size":  {MaxSize: 0, MaxWait: time.Second, Flush: ok},
		"wait":  {MaxSize: 1, MaxWait: 0, Flush: ok},
		"flush": {MaxSize: 1, MaxWait: time.Second},
	} {
		if _, err := New(cfg); err == nil {
			t.Errorf("%s: expected an error", name)
		}
	}
}

func TestFlushBySize_AndTimerForTheRest(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		rec := newRecorder()
		b := newBatcher(t, 3, 100*time.Millisecond, rec.flush)

		add(t, b, 1, 2, 3, 4, 5, 6, 7)
		synctest.Wait()

		got := rec.snapshot()
		if len(got) != 2 || !reflect.DeepEqual(got[0].items, []int{1, 2, 3}) || !reflect.DeepEqual(got[1].items, []int{4, 5, 6}) {
			t.Fatalf("after 7 items: %+v", got)
		}
		if got[0].at != 0 || got[1].at != 0 {
			t.Fatalf("full batches must be flushed immediately: %+v", got)
		}

		sleep(100 * time.Millisecond)
		got = rec.snapshot()
		if len(got) != 3 || !reflect.DeepEqual(got[2].items, []int{7}) || got[2].at != 100*time.Millisecond {
			t.Fatalf("partial batch must flush at MaxWait: %+v", got)
		}
		_ = b.Close(context.Background())
	})
}

func TestTimerStartsAtFirstItemAndDoesNotSlide(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		rec := newRecorder()
		b := newBatcher(t, 10, 100*time.Millisecond, rec.flush)

		add(t, b, 1)
		sleep(60 * time.Millisecond)
		add(t, b, 2) // не должен продлевать ожидание первого
		sleep(40 * time.Millisecond)

		got := rec.snapshot()
		if len(got) != 1 || got[0].at != 100*time.Millisecond || !reflect.DeepEqual(got[0].items, []int{1, 2}) {
			t.Fatalf("got %+v, want one flush [1 2] at 100ms", got)
		}
		_ = b.Close(context.Background())
	})
}

func TestNextBatchGetsItsOwnTimer(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		rec := newRecorder()
		b := newBatcher(t, 2, 100*time.Millisecond, rec.flush)

		add(t, b, 1, 2) // сразу уходит по размеру
		sleep(30 * time.Millisecond)
		add(t, b, 3)
		sleep(100 * time.Millisecond)

		got := rec.snapshot()
		if len(got) != 2 || got[1].at != 130*time.Millisecond || !reflect.DeepEqual(got[1].items, []int{3}) {
			t.Fatalf("got %+v: the second batch must flush 100ms after its first item (t=130ms)", got)
		}
		_ = b.Close(context.Background())
	})
}

func TestCloseFlushesPartialBatchImmediately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		rec := newRecorder()
		b := newBatcher(t, 10, time.Hour, rec.flush)
		add(t, b, 1, 2)

		if err := b.Close(context.Background()); err != nil {
			t.Fatal(err)
		}

		got := rec.snapshot()
		if len(got) != 1 || !reflect.DeepEqual(got[0].items, []int{1, 2}) || got[0].at != 0 {
			t.Fatalf("got %+v", got)
		}
	})
}

func TestCloseWithNothingPending_NoFlush(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		rec := newRecorder()
		b := newBatcher(t, 10, time.Hour, rec.flush)

		if err := b.Close(context.Background()); err != nil {
			t.Fatal(err)
		}
		if len(rec.snapshot()) != 0 {
			t.Fatal("empty batch must not be flushed")
		}
	})
}

func TestAddAfterClose(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		b := newBatcher(t, 2, time.Second, func([]int) error { return nil })
		_ = b.Close(context.Background())

		if err := b.Add(context.Background(), 1); !errors.Is(err, ErrClosed) {
			t.Fatalf("Add after Close = %v, want ErrClosed", err)
		}
		if err := b.Close(context.Background()); err != nil {
			t.Fatalf("second Close = %v", err)
		}
	})
}

func TestFlushErrorsGoToOnError_AndProcessingContinues(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		boom := errors.New("db down")
		var delivered [][]int
		var failed []struct {
			batch []int
			err   error
		}
		b, err := New(Config[int]{
			MaxSize: 2,
			MaxWait: time.Second,
			Flush: func(batch []int) error {
				if batch[0] == 1 {
					return boom
				}
				delivered = append(delivered, batch)
				return nil
			},
			OnError: func(batch []int, err error) {
				failed = append(failed, struct {
					batch []int
					err   error
				}{batch, err})
			},
		})
		if err != nil {
			t.Fatal(err)
		}

		add(t, b, 1, 2, 3, 4)
		_ = b.Close(context.Background())

		if len(failed) != 1 || !errors.Is(failed[0].err, boom) || !reflect.DeepEqual(failed[0].batch, []int{1, 2}) {
			t.Fatalf("failed = %+v", failed)
		}
		if !reflect.DeepEqual(delivered, [][]int{{3, 4}}) {
			t.Fatalf("delivered = %v", delivered)
		}
	})
}

func TestFlushNeverOverlapsAndKeepsOrder(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var running, peak atomic.Int32
		var order []int
		release := make(chan struct{})
		b := newBatcher(t, 2, time.Second, func(batch []int) error {
			cur := running.Add(1)
			if cur > peak.Load() {
				peak.Store(cur)
			}
			<-release
			order = append(order, batch...)
			running.Add(-1)
			return nil
		})

		go func() {
			for i := 1; i <= 8; i++ {
				_ = b.Add(context.Background(), i)
			}
		}()
		synctest.Wait()
		for i := 0; i < 4; i++ {
			release <- struct{}{}
			synctest.Wait()
		}
		_ = b.Close(context.Background())

		if peak.Load() != 1 {
			t.Fatalf("%d concurrent Flush calls", peak.Load())
		}
		if !reflect.DeepEqual(order, []int{1, 2, 3, 4, 5, 6, 7, 8}) {
			t.Fatalf("order = %v", order)
		}
	})
}

func TestFlushReceivesItsOwnSlice(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var kept [][]int
		b := newBatcher(t, 2, time.Second, func(batch []int) error {
			kept = append(kept, batch) // пользователь сохраняет срез
			return nil
		})

		add(t, b, 1, 2, 3, 4)
		_ = b.Close(context.Background())

		if !reflect.DeepEqual(kept, [][]int{{1, 2}, {3, 4}}) {
			t.Fatalf("kept = %v: batches must not share a reused buffer", kept)
		}
	})
}

func TestAddBlocksDuringSlowFlush_AndHonoursContext(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		release := make(chan struct{})
		var flushed [][]int
		b := newBatcher(t, 1, time.Second, func(batch []int) error {
			<-release
			flushed = append(flushed, batch)
			return nil
		})

		add(t, b, 1) // loop ушёл во Flush и будет там, пока не отпустим
		synctest.Wait()

		ctx, cancel := context.WithTimeout(context.Background(), 50*time.Millisecond)
		defer cancel()
		start := time.Now()
		err := b.Add(ctx, 2)

		if !errors.Is(err, context.DeadlineExceeded) || time.Since(start) != 50*time.Millisecond {
			t.Fatalf("err=%v after %v: Add must wait and give up at the deadline", err, time.Since(start))
		}

		close(release)
		_ = b.Close(context.Background())
		if !reflect.DeepEqual(flushed, [][]int{{1}}) {
			t.Fatalf("flushed = %v: the item rejected by Add must not appear", flushed)
		}
	})
}

func TestCloseContextExpiresWhileFlushIsStuck(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		release := make(chan struct{})
		b := newBatcher(t, 1, time.Second, func([]int) error { <-release; return nil })
		add(t, b, 1)
		synctest.Wait()

		ctx, cancel := context.WithTimeout(context.Background(), 100*time.Millisecond)
		defer cancel()
		err := b.Close(ctx)

		if !errors.Is(err, context.DeadlineExceeded) {
			t.Fatalf("Close = %v, want DeadlineExceeded", err)
		}
		close(release) // отпускаем: завершение доделается само, горутин не останется
		if err := b.Close(context.Background()); err != nil {
			t.Fatalf("second Close = %v", err)
		}
	})
}

func TestAddBlockedWhenClosed_ReturnsErrClosed(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		release := make(chan struct{})
		b := newBatcher(t, 1, time.Second, func([]int) error { <-release; return nil })
		add(t, b, 1)
		synctest.Wait()

		errc := make(chan error, 1)
		go func() { errc <- b.Add(context.Background(), 2) }()
		synctest.Wait() // Add заблокирован: loop занят Flush

		closeCtx, cancel := context.WithTimeout(context.Background(), time.Millisecond)
		defer cancel()
		_ = b.Close(closeCtx)
		synctest.Wait()

		if err := <-errc; !errors.Is(err, ErrClosed) {
			t.Fatalf("blocked Add = %v, want ErrClosed", err)
		}
		close(release)
		_ = b.Close(context.Background())
	})
}

func TestConcurrentAdders_NothingLostNothingDuplicated(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		var mu sync.Mutex
		seen := map[int]int{}
		b := newBatcher(t, 7, 10*time.Millisecond, func(batch []int) error {
			mu.Lock()
			defer mu.Unlock()
			for _, v := range batch {
				seen[v]++
			}
			return nil
		})

		var wg sync.WaitGroup
		for g := 0; g < 10; g++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				for i := 0; i < 100; i++ {
					if err := b.Add(context.Background(), g*100+i); err != nil {
						t.Error(err)
					}
				}
			}()
		}
		wg.Wait()
		_ = b.Close(context.Background())

		if len(seen) != 1000 {
			t.Fatalf("%d distinct items delivered, want 1000", len(seen))
		}
		for v, n := range seen {
			if n != 1 {
				t.Fatalf("item %d delivered %d times", v, n)
			}
		}
	})
}

// sleep двигает фейковое время и даёт фоновым горутинам отработать
// все события, наступившие в этот момент.
func sleep(d time.Duration) {
	time.Sleep(d)
	synctest.Wait()
}
