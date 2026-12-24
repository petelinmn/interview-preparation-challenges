package goroutines

import (
	"errors"
	"reflect"
	"strings"
	"sync/atomic"
	"testing"
	"time"
)

// newBarrier возвращает функцию, которая блокируется, пока её не вызовут n
// раз одновременно. Если задачи выполняются по очереди, ожидание истечёт
// и функция вернёт false.
func newBarrier(n int) func() bool {
	var arrived atomic.Int32
	all := make(chan struct{})
	return func() bool {
		if arrived.Add(1) == int32(n) {
			close(all)
		}
		select {
		case <-all:
			return true
		case <-time.After(2 * time.Second):
			return false
		}
	}
}

func TestParallelSum(t *testing.T) {
	nums := make([]int, 1000)
	want := 0
	for i := range nums {
		nums[i] = i + 1
		want += nums[i]
	}
	for _, parts := range []int{-1, 0, 1, 4, 7, 999, 1000, 5000} {
		if got := ParallelSum(nums, parts); got != want {
			t.Errorf("ParallelSum(parts=%d) = %d, want %d", parts, got, want)
		}
	}
	if ParallelSum(nil, 4) != 0 {
		t.Fatal("empty input must give 0")
	}
}

func TestMapParallel(t *testing.T) {
	in := []string{"a", "b", "c", "d", "e"}
	wait := newBarrier(len(in))
	var notConcurrent atomic.Bool
	got := MapParallel(in, func(s string) string {
		if !wait() {
			notConcurrent.Store(true)
		}
		return strings.ToUpper(s)
	})
	if notConcurrent.Load() {
		t.Fatal("f calls must run concurrently (all 5 must be in flight at once)")
	}
	if !reflect.DeepEqual(got, []string{"A", "B", "C", "D", "E"}) {
		t.Fatalf("got %v, order must match input", got)
	}
	if got := MapParallel(nil, strings.ToUpper); got == nil || len(got) != 0 {
		t.Fatalf("empty: %#v, want empty non-nil", got)
	}
}

func TestRunAll(t *testing.T) {
	boom := errors.New("boom")
	wait := newBarrier(3)
	var notConcurrent atomic.Bool
	task := func(err error) func() error {
		return func() error {
			if !wait() {
				notConcurrent.Store(true)
			}
			return err
		}
	}
	errs := RunAll([]func() error{task(nil), task(boom), task(nil)})
	if notConcurrent.Load() {
		t.Fatal("tasks must run concurrently")
	}
	if len(errs) != 3 || errs[0] != nil || !errors.Is(errs[1], boom) || errs[2] != nil {
		t.Fatalf("errs = %v", errs)
	}
	if got := RunAll(nil); len(got) != 0 {
		t.Fatalf("no tasks: %v", got)
	}
}

func TestProcessWithWorkers(t *testing.T) {
	jobs := []int{1, 2, 3, 4, 5, 6, 7, 8}
	wait := newBarrier(3) // первые три вызова должны идти одновременно
	var cur, peak atomic.Int32
	var notConcurrent atomic.Bool
	got := ProcessWithWorkers(jobs, 3, func(n int) int {
		c := cur.Add(1)
		defer cur.Add(-1)
		for {
			p := peak.Load()
			if c <= p || peak.CompareAndSwap(p, c) {
				break
			}
		}
		if !wait() {
			notConcurrent.Store(true)
		}
		return n * n
	})
	if notConcurrent.Load() {
		t.Fatal("3 workers must process jobs concurrently")
	}
	if peak.Load() > 3 {
		t.Fatalf("peak concurrency = %d, must not exceed workers (3)", peak.Load())
	}
	if !reflect.DeepEqual(got, []int{1, 4, 9, 16, 25, 36, 49, 64}) {
		t.Fatalf("got %v", got)
	}

	for _, workers := range []int{0, -2} { // некорректное число воркеров: один воркер
		if got := ProcessWithWorkers([]int{1, 2}, workers, func(n int) int { return n + 1 }); !reflect.DeepEqual(got, []int{2, 3}) {
			t.Fatalf("workers=%d: got %v", workers, got)
		}
	}
	if got := ProcessWithWorkers(nil, 4, func(n int) int { return n }); len(got) != 0 {
		t.Fatalf("no jobs: %v", got)
	}
}
