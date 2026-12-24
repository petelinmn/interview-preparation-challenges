package mapsx

import (
	"reflect"
	"slices"
	"testing"
)

func TestWordCount(t *testing.T) {
	got := WordCount([]string{"a", "b", "a", "a"})
	if !reflect.DeepEqual(got, map[string]int{"a": 3, "b": 1}) {
		t.Fatalf("got %v", got)
	}
	for _, in := range [][]string{nil, {}} {
		if got := WordCount(in); got == nil || len(got) != 0 {
			t.Fatalf("WordCount(%v) = %#v, want empty non-nil map", in, got)
		}
	}
}

func TestInvert(t *testing.T) {
	got := Invert(map[string]int{"c": 1, "a": 1, "b": 2})
	want := map[int][]string{1: {"a", "c"}, 2: {"b"}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
	if got := Invert(nil); len(got) != 0 {
		t.Fatalf("nil: got %v", got)
	}
}

func TestSortedKeys(t *testing.T) {
	got := SortedKeys(map[string]int{"b": 1, "c": 2, "a": 3})
	if !slices.Equal(got, []string{"a", "b", "c"}) {
		t.Fatalf("got %v", got)
	}
	if got := SortedKeys(nil); got == nil || len(got) != 0 {
		t.Fatalf("nil map: got %#v, want empty non-nil", got)
	}
}

func TestGroupByLen(t *testing.T) {
	got := GroupByLen([]string{"go", "c", "rust", "ab", "да"})
	want := map[int][]string{1: {"c"}, 2: {"go", "ab", "да"}, 4: {"rust"}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
}

func TestMerge(t *testing.T) {
	a := map[string]int{"x": 1, "y": 2}
	b := map[string]int{"y": 10, "z": 3}
	got := Merge(a, b)
	if !reflect.DeepEqual(got, map[string]int{"x": 1, "y": 12, "z": 3}) {
		t.Fatalf("got %v", got)
	}
	if !reflect.DeepEqual(a, map[string]int{"x": 1, "y": 2}) || !reflect.DeepEqual(b, map[string]int{"y": 10, "z": 3}) {
		t.Fatalf("inputs mutated: %v %v", a, b)
	}
	if got := Merge(nil, nil); got == nil || len(got) != 0 {
		t.Fatalf("nil+nil: got %#v, want empty non-nil", got)
	}
	if got := Merge(nil, b); !reflect.DeepEqual(got, b) {
		t.Fatalf("nil+b: got %v", got)
	}
}

func TestHasAll(t *testing.T) {
	m := map[string]int{"a": 0, "b": 1} // ключ с нулевым значением всё равно присутствует
	if !HasAll(m, "a", "b") || !HasAll(m) || !HasAll(nil) {
		t.Fatal("expected true")
	}
	if HasAll(m, "a", "z") || HasAll(nil, "a") {
		t.Fatal("expected false")
	}
}
