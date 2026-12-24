package generics

import (
	"reflect"
	"strconv"
	"testing"
)

func lessInt(a, b int) bool { return a < b }

func TestSet_BasicOperations(t *testing.T) {
	s := NewSet(3, 1, 3, 2, 1)

	if s.Len() != 3 || !s.Has(1) || !s.Has(2) || !s.Has(3) || s.Has(4) {
		t.Fatalf("set = %v", s.Sorted(lessInt))
	}
	s.Add(4)
	s.Add(4)
	s.Remove(1)
	s.Remove(100)
	if !reflect.DeepEqual(s.Sorted(lessInt), []int{2, 3, 4}) {
		t.Fatalf("set = %v", s.Sorted(lessInt))
	}
}

func TestSet_ZeroValueIsUsable(t *testing.T) {
	var s Set[string]

	if s.Len() != 0 || s.Has("x") {
		t.Fatal("zero Set must be empty")
	}
	s.Remove("x")
	s.Add("x")
	if !s.Has("x") || s.Len() != 1 {
		t.Fatal("Add on the zero value must work")
	}
}

func TestSet_Algebra(t *testing.T) {
	a := NewSet(1, 2, 3, 4)
	b := NewSet(3, 4, 5)

	union := a.Union(b).Sorted(lessInt)
	inter := a.Intersect(b).Sorted(lessInt)
	diff := a.Difference(b).Sorted(lessInt)
	rdiff := b.Difference(a).Sorted(lessInt)

	if !reflect.DeepEqual(union, []int{1, 2, 3, 4, 5}) ||
		!reflect.DeepEqual(inter, []int{3, 4}) ||
		!reflect.DeepEqual(diff, []int{1, 2}) ||
		!reflect.DeepEqual(rdiff, []int{5}) {
		t.Fatalf("union=%v inter=%v diff=%v rdiff=%v", union, inter, diff, rdiff)
	}
}

func TestSet_AlgebraDoesNotMutateOperands(t *testing.T) {
	a := NewSet(1, 2)
	b := NewSet(2, 3)

	a.Union(b)
	a.Intersect(b)
	a.Difference(b)

	if !reflect.DeepEqual(a.Sorted(lessInt), []int{1, 2}) || !reflect.DeepEqual(b.Sorted(lessInt), []int{2, 3}) {
		t.Fatalf("a=%v b=%v", a.Sorted(lessInt), b.Sorted(lessInt))
	}
}

func TestSet_AlgebraResultIsIndependent(t *testing.T) {
	a := NewSet(1, 2)
	u := a.Union(NewSet[int]())
	u.Add(99)
	if a.Has(99) {
		t.Fatal("result shares storage with the receiver")
	}
}

func TestSet_AlgebraWithZeroValues(t *testing.T) {
	var empty Set[int]
	a := NewSet(1, 2)

	if got := a.Union(&empty).Len(); got != 2 {
		t.Fatalf("union with empty = %d", got)
	}
	if got := a.Intersect(&empty).Len(); got != 0 {
		t.Fatalf("intersect with empty = %d", got)
	}
	if got := a.Difference(&empty).Len(); got != 2 {
		t.Fatalf("difference with empty = %d", got)
	}
	if got := empty.Union(a).Len(); got != 2 {
		t.Fatalf("empty union a = %d", got)
	}
}

type point struct{ X, Y int }

func TestSet_StructElements(t *testing.T) {
	s := NewSet(point{1, 2}, point{1, 2}, point{2, 1})
	if s.Len() != 2 || !s.Has(point{2, 1}) {
		t.Fatalf("len=%d", s.Len())
	}
}

func TestMap(t *testing.T) {
	got := Map([]int{1, 2, 3}, strconv.Itoa)
	if !reflect.DeepEqual(got, []string{"1", "2", "3"}) {
		t.Fatalf("got %v", got)
	}
	for _, in := range [][]int{nil, {}} {
		if out := Map(in, strconv.Itoa); out == nil || len(out) != 0 {
			t.Fatalf("empty input must give empty non-nil result, got %#v", out)
		}
	}
}

func TestFilter(t *testing.T) {
	src := []int{1, 2, 3, 4, 5}
	got := Filter(src, func(v int) bool { return v%2 == 1 })

	if !reflect.DeepEqual(got, []int{1, 3, 5}) {
		t.Fatalf("got %v", got)
	}
	if !reflect.DeepEqual(src, []int{1, 2, 3, 4, 5}) {
		t.Fatalf("source modified: %v", src)
	}
	if out := Filter([]int(nil), func(int) bool { return true }); out == nil {
		t.Fatal("empty input must give non-nil result")
	}
}

func TestGroupBy(t *testing.T) {
	words := []string{"apple", "avocado", "banana", "blueberry", "cherry", "apricot"}

	got := GroupBy(words, func(w string) byte { return w[0] })

	want := map[byte][]string{
		'a': {"apple", "avocado", "apricot"},
		'b': {"banana", "blueberry"},
		'c': {"cherry"},
	}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}
