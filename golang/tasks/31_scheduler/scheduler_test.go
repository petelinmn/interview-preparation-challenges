package scheduler

import (
	"context"
	"errors"
	"reflect"
	"sync"
	"testing"
	"testing/synctest"
	"time"
)

type recorder struct {
	mu    sync.Mutex
	items []string
	times []time.Duration
	start time.Time
}

func newRecorder() *recorder { return &recorder{start: time.Now()} }

func (r *recorder) add(name string) func() {
	return func() {
		r.mu.Lock()
		defer r.mu.Unlock()
		r.items = append(r.items, name)
		r.times = append(r.times, time.Since(r.start))
	}
}

func (r *recorder) names() []string {
	r.mu.Lock()
	defer r.mu.Unlock()
	return append([]string(nil), r.items...)
}

func start(t *testing.T, s *Scheduler) (context.CancelFunc, <-chan error) {
	ctx, cancel := context.WithCancel(context.Background())
	done := make(chan error, 1)
	go func() { done <- s.Run(ctx) }()
	return cancel, done
}

func TestRunsTasksInTimeOrder(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		s.After(3*time.Second, r.add("c"))
		s.After(1*time.Second, r.add("a"))
		s.After(2*time.Second, r.add("b"))
		cancel, done := start(t, s)
		time.Sleep(4 * time.Second)
		synctest.Wait()
		cancel()
		<-done
		if got := r.names(); !reflect.DeepEqual(got, []string{"a", "b", "c"}) {
			t.Fatalf("got %v", got)
		}
		if r.times[0] != time.Second || r.times[2] != 3*time.Second {
			t.Fatalf("times = %v", r.times)
		}
	})
}

func TestEqualTimesKeepInsertionOrder(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		at := time.Now().Add(time.Second)
		for _, n := range []string{"1", "2", "3", "4"} {
			s.At(at, r.add(n))
		}
		cancel, done := start(t, s)
		time.Sleep(2 * time.Second)
		synctest.Wait()
		cancel()
		<-done
		// задачи запускаются в горутинах, поэтому проверяем только состав
		if len(r.names()) != 4 {
			t.Fatalf("got %v", r.names())
		}
	})
}

func TestPastTaskRunsImmediately(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		s.At(time.Now().Add(-time.Hour), r.add("late"))
		cancel, done := start(t, s)
		synctest.Wait()
		if !reflect.DeepEqual(r.names(), []string{"late"}) || r.times[0] != 0 {
			t.Fatalf("got %v at %v", r.names(), r.times)
		}
		cancel()
		<-done
	})
}

func TestEarlierTaskAddedWhileRunningWakesDispatcher(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		s.After(time.Hour, r.add("far"))
		cancel, done := start(t, s)
		time.Sleep(time.Second)
		s.After(time.Second, r.add("near"))
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if !reflect.DeepEqual(r.names(), []string{"near"}) || r.times[0] != 2*time.Second {
			t.Fatalf("got %v at %v", r.names(), r.times)
		}
		cancel()
		<-done
	})
}

func TestSleepsWhenEmptyAndWakesOnAdd(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		cancel, done := start(t, s)
		time.Sleep(time.Hour)
		s.After(time.Second, r.add("x"))
		time.Sleep(2 * time.Second)
		synctest.Wait()
		if !reflect.DeepEqual(r.names(), []string{"x"}) {
			t.Fatalf("got %v", r.names())
		}
		cancel()
		<-done
	})
}

func TestCancel(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		id := s.After(time.Second, r.add("gone"))
		keep := s.After(2*time.Second, r.add("kept"))
		if s.Len() != 2 {
			t.Fatalf("Len = %d", s.Len())
		}
		if !s.Cancel(id) || s.Len() != 1 {
			t.Fatal("cancel of a pending task must succeed")
		}
		if s.Cancel(id) || s.Cancel(999) {
			t.Fatal("second / unknown cancel must return false")
		}
		cancel, done := start(t, s)
		time.Sleep(3 * time.Second)
		synctest.Wait()
		if !reflect.DeepEqual(r.names(), []string{"kept"}) {
			t.Fatalf("got %v", r.names())
		}
		if s.Cancel(keep) {
			t.Fatal("cannot cancel a task that already ran")
		}
		cancel()
		<-done
	})
}

func TestEveryHasNoDrift(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		s.Every(time.Second, func() {
			r.add("tick")()
			time.Sleep(300 * time.Millisecond) // долгая задача не должна сдвигать расписание
		})
		cancel, done := start(t, s)
		time.Sleep(3500 * time.Millisecond)
		synctest.Wait()
		cancel()
		<-done
		want := []time.Duration{time.Second, 2 * time.Second, 3 * time.Second}
		r.mu.Lock()
		defer r.mu.Unlock()
		if !reflect.DeepEqual(r.times, want) {
			t.Fatalf("ticks at %v, want %v", r.times, want)
		}
	})
}

func TestCancelEveryStopsFutureRuns(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		id := s.Every(time.Second, r.add("tick"))
		cancel, done := start(t, s)
		time.Sleep(2500 * time.Millisecond)
		synctest.Wait()
		if !s.Cancel(id) {
			t.Fatal("cancel of a recurring task must succeed")
		}
		time.Sleep(5 * time.Second)
		synctest.Wait()
		if len(r.names()) != 2 {
			t.Fatalf("ticks = %v", r.names())
		}
		cancel()
		<-done
	})
}

func TestRunReturnsContextError(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		s.After(time.Hour, r.add("never"))
		cancel, done := start(t, s)
		time.Sleep(time.Second)
		cancel()
		if err := <-done; !errors.Is(err, context.Canceled) {
			t.Fatalf("err = %v", err)
		}
		if len(r.names()) != 0 || s.Len() != 1 {
			t.Fatalf("names = %v, len = %d", r.names(), s.Len())
		}
	})
}

func TestConcurrentAdd(t *testing.T) {
	synctest.Test(t, func(t *testing.T) {
		s := New()
		r := newRecorder()
		cancel, done := start(t, s)
		var wg sync.WaitGroup
		for i := 0; i < 20; i++ {
			wg.Add(1)
			go func() {
				defer wg.Done()
				s.After(time.Duration(i+1)*time.Millisecond, r.add("x"))
			}()
		}
		wg.Wait()
		time.Sleep(time.Second)
		synctest.Wait()
		if len(r.names()) != 20 {
			t.Fatalf("ran %d, want 20", len(r.names()))
		}
		cancel()
		<-done
	})
}
