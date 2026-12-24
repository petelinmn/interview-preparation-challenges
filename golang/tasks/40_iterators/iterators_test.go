package iterators

import (
	"iter"
	"reflect"
	"slices"
	"testing"
)

func ringOf(capacity int, xs ...int) *Ring[int] {
	r := NewRing[int](capacity)
	for _, x := range xs {
		r.Push(x)
	}
	return r
}

func TestRingFillsAndOverwritesOldest(t *testing.T) {
	r := ringOf(3, 1, 2)
	if r.Len() != 2 || !reflect.DeepEqual(Collect(r.All()), []int{1, 2}) {
		t.Fatalf("got %v", Collect(r.All()))
	}
	r.Push(3)
	r.Push(4)
	r.Push(5)
	if r.Len() != 3 || !reflect.DeepEqual(Collect(r.All()), []int{3, 4, 5}) {
		t.Fatalf("got %v", Collect(r.All()))
	}
}

func TestRingCapacityBelowOne(t *testing.T) {
	r := ringOf(0, 1, 2, 3)
	if !reflect.DeepEqual(Collect(r.All()), []int{3}) {
		t.Fatalf("got %v", Collect(r.All()))
	}
}

func TestRingBackward(t *testing.T) {
	r := ringOf(3, 1, 2, 3, 4)
	var idx, vals []int
	for i, v := range r.Backward() {
		idx = append(idx, i)
		vals = append(vals, v)
	}
	if !reflect.DeepEqual(idx, []int{0, 1, 2}) || !reflect.DeepEqual(vals, []int{4, 3, 2}) {
		t.Fatalf("idx %v vals %v", idx, vals)
	}
}

func TestRingBreakStopsIteration(t *testing.T) {
	r := ringOf(5, 1, 2, 3, 4, 5)
	seen := 0
	for range r.All() {
		seen++
		if seen == 2 {
			break
		}
	}
	for range r.Backward() {
		seen++
		break
	}
	if seen != 3 {
		t.Fatalf("seen = %d", seen)
	}
}

func TestRingIsReiterable(t *testing.T) {
	r := ringOf(3, 1, 2, 3)
	if !reflect.DeepEqual(Collect(r.All()), Collect(r.All())) {
		t.Fatal("second pass must start from the beginning")
	}
}

func counting(n int, calls *int) iter.Seq[int] {
	return func(yield func(int) bool) {
		for i := 0; i < n; i++ {
			*calls++
			if !yield(i) {
				return
			}
		}
	}
}

func TestMapAndFilter(t *testing.T) {
	sq := Map(slices.Values([]int{1, 2, 3, 4}), func(x int) int { return x * x })
	ev := Filter(sq, func(x int) bool { return x%2 == 0 })
	if got := Collect(ev); !reflect.DeepEqual(got, []int{4, 16}) {
		t.Fatalf("got %v", got)
	}
	strs := Map(slices.Values([]int{1, 2}), func(x int) string { return string(rune('a' + x)) })
	if got := Collect(strs); !reflect.DeepEqual(got, []string{"b", "c"}) {
		t.Fatalf("got %v", got)
	}
}

func TestAdaptersAreLazy(t *testing.T) {
	calls := 0
	seq := Map(counting(100, &calls), func(x int) int { return x })
	if calls != 0 {
		t.Fatal("building the pipeline must not read the source")
	}
	for range seq {
		break
	}
	if calls != 1 {
		t.Fatalf("calls = %d, want 1", calls)
	}
}

func TestTakeDoesNotPullExtraElement(t *testing.T) {
	calls := 0
	got := Collect(Take(counting(100, &calls), 3))
	if !reflect.DeepEqual(got, []int{0, 1, 2}) || calls != 3 {
		t.Fatalf("got %v, source calls = %d (must be 3)", got, calls)
	}
	if got := Collect(Take(slices.Values([]int{1, 2}), 5)); !reflect.DeepEqual(got, []int{1, 2}) {
		t.Fatalf("got %v", got)
	}
	if got := Collect(Take(Fib(), 0)); len(got) != 0 {
		t.Fatalf("got %v", got)
	}
}

func TestFibWithTake(t *testing.T) {
	if got := Collect(Take(Fib(), 10)); !reflect.DeepEqual(got, []int{0, 1, 1, 2, 3, 5, 8, 13, 21, 34}) {
		t.Fatalf("got %v", got)
	}
	evens := Collect(Take(Filter(Fib(), func(x int) bool { return x%2 == 0 }), 4))
	if !reflect.DeepEqual(evens, []int{0, 2, 8, 34}) {
		t.Fatalf("got %v", evens)
	}
}

func TestChunk(t *testing.T) {
	got := Collect(Chunk(slices.Values([]int{1, 2, 3, 4, 5}), 2))
	if !reflect.DeepEqual(got, [][]int{{1, 2}, {3, 4}, {5}}) {
		t.Fatalf("got %v", got)
	}
	if got := Collect(Chunk(slices.Values([]int{}), 3)); len(got) != 0 {
		t.Fatalf("got %v", got)
	}
	// партии независимы
	saved := Collect(Chunk(slices.Values([]int{1, 2, 3, 4}), 2))
	saved[0][0] = 99
	if saved[1][0] != 3 {
		t.Fatal("chunks must not share memory")
	}
}

func TestChunkEarlyBreakAndPanic(t *testing.T) {
	for c := range Chunk(Fib(), 3) {
		if len(c) != 3 {
			t.Fatalf("chunk = %v", c)
		}
		break
	}
	defer func() {
		if r := recover(); r != "size must be positive" {
			t.Fatalf("recover = %v", r)
		}
	}()
	Chunk(slices.Values([]int{1}), 0)
}

func TestZip(t *testing.T) {
	var as []int
	var bs []string
	for a, b := range Zip(slices.Values([]int{1, 2, 3}), slices.Values([]string{"x", "y"})) {
		as = append(as, a)
		bs = append(bs, b)
	}
	if !reflect.DeepEqual(as, []int{1, 2}) || !reflect.DeepEqual(bs, []string{"x", "y"}) {
		t.Fatalf("as=%v bs=%v", as, bs)
	}
}

func TestZipStopsSecondSourceOnEarlyExit(t *testing.T) {
	stopped := false
	second := func(yield func(int) bool) {
		defer func() { stopped = true }()
		for i := 0; ; i++ {
			if !yield(i) {
				return
			}
		}
	}
	for range Zip(Fib(), iter.Seq[int](second)) {
		break
	}
	if !stopped {
		t.Fatal("Zip must call stop() so the pulled iterator is released")
	}
}

func TestCollectEmptyIsNotNil(t *testing.T) {
	got := Collect(slices.Values([]int{}))
	if got == nil || len(got) != 0 {
		t.Fatalf("got %#v", got)
	}
}
