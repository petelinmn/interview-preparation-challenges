package iterators

import (
	"slices"
	"testing"
)

func TestCount(t *testing.T) {
	if got := ToSlice(Count(4)); !slices.Equal(got, []int{0, 1, 2, 3}) {
		t.Fatalf("Count(4) = %v", got)
	}
	for _, n := range []int{0, -2} {
		if got := ToSlice(Count(n)); got == nil || len(got) != 0 {
			t.Fatalf("Count(%d) = %#v, want empty non-nil", n, got)
		}
	}
	var seen []int
	for v := range Count(1_000_000_000) { // не должен считать всё до конца
		seen = append(seen, v)
		if v == 2 {
			break
		}
	}
	if !slices.Equal(seen, []int{0, 1, 2}) {
		t.Fatalf("early break: %v", seen)
	}
}

func TestFibAndTake(t *testing.T) {
	got := ToSlice(TakeSeq(Fib(), 10))
	if !slices.Equal(got, []int{0, 1, 1, 2, 3, 5, 8, 13, 21, 34}) {
		t.Fatalf("Fib = %v", got)
	}
}

func TestFilterMapLazy(t *testing.T) {
	evens := FilterSeq(Count(10), func(n int) bool { return n%2 == 0 })
	squares := MapSeq(evens, func(n int) string { return string(rune('a' + n)) })
	if got := ToSlice(squares); !slices.Equal(got, []string{"a", "c", "e", "g", "i"}) {
		t.Fatalf("got %v", got)
	}

	// Ленивость: к бесконечному источнику применяем фильтр и берём 3 значения.
	odd := FilterSeq(Fib(), func(n int) bool { return n%2 == 1 })
	if got := ToSlice(TakeSeq(odd, 4)); !slices.Equal(got, []int{1, 1, 3, 5}) {
		t.Fatalf("odd fibs = %v", got)
	}
}

func TestTakeSeqStopsWithoutExtraPull(t *testing.T) {
	produced := 0
	source := func(yield func(int) bool) {
		for i := 0; ; i++ {
			produced++
			if !yield(i) {
				return
			}
		}
	}
	got := ToSlice(TakeSeq(source, 3))
	if !slices.Equal(got, []int{0, 1, 2}) {
		t.Fatalf("got %v", got)
	}
	if produced != 3 {
		t.Fatalf("source produced %d values, want exactly 3 (no extra pull after the n-th)", produced)
	}

	produced = 0
	if got := ToSlice(TakeSeq(source, 0)); len(got) != 0 || produced != 0 {
		t.Fatalf("n=0: got %v, produced %d; the source must not even start", got, produced)
	}
}

func TestMapStopsEarly(t *testing.T) {
	calls := 0
	m := MapSeq(Count(100), func(n int) int { calls++; return n })
	for v := range m {
		if v == 1 {
			break
		}
	}
	if calls != 2 {
		t.Fatalf("f called %d times, want 2", calls)
	}
}

func TestZip(t *testing.T) {
	var keys []string
	var vals []int
	for k, v := range Zip([]string{"a", "b", "c"}, []int{1, 2}) { // до короткого
		keys = append(keys, k)
		vals = append(vals, v)
	}
	if !slices.Equal(keys, []string{"a", "b"}) || !slices.Equal(vals, []int{1, 2}) {
		t.Fatalf("keys=%v vals=%v", keys, vals)
	}
	n := 0
	for range Zip([]int{1, 2, 3}, []int{4, 5, 6}) {
		n++
		break // остановка не должна паниковать
	}
	if n != 1 {
		t.Fatalf("n = %d", n)
	}
	for range Zip[int, int](nil, []int{1}) {
		t.Fatal("nil slice must give empty zip")
	}
}
