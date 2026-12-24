package generics

import (
	"reflect"
	"strconv"
	"strings"
	"testing"
)

func TestMapFilterReduce(t *testing.T) {
	got := Map([]int{1, 2, 3}, strconv.Itoa)
	if !reflect.DeepEqual(got, []string{"1", "2", "3"}) {
		t.Fatalf("Map = %v", got)
	}
	if got := Map([]int(nil), strconv.Itoa); got == nil || len(got) != 0 {
		t.Fatalf("Map(nil) = %#v, want empty non-nil", got)
	}

	even := Filter([]int{1, 2, 3, 4}, func(n int) bool { return n%2 == 0 })
	if !reflect.DeepEqual(even, []int{2, 4}) {
		t.Fatalf("Filter = %v", even)
	}
	if got := Filter([]string{"a"}, func(string) bool { return false }); got == nil || len(got) != 0 {
		t.Fatalf("Filter none = %#v, want empty non-nil", got)
	}

	sum := Reduce([]int{1, 2, 3, 4}, 0, func(a, x int) int { return a + x })
	joined := Reduce([]string{"a", "b", "c"}, "", func(acc, s string) string { return acc + s })
	count := Reduce([]string{"x", "yy"}, 0, func(a int, s string) int { return a + len(s) }) // тип аккумулятора отличается
	if sum != 10 || joined != "abc" || count != 3 {
		t.Fatalf("Reduce: %d %q %d", sum, joined, count)
	}
	if Reduce([]int(nil), 42, func(a, x int) int { return a + x }) != 42 {
		t.Fatal("Reduce on empty must return init")
	}
}

func TestMax(t *testing.T) {
	if m, ok := Max(3, 9, 4); !ok || m != 9 {
		t.Fatalf("Max ints = %d, %v", m, ok)
	}
	if m, ok := Max("b", "zz", "a"); !ok || m != "zz" {
		t.Fatalf("Max strings = %q, %v", m, ok)
	}
	if m, ok := Max(1.5, -2.0); !ok || m != 1.5 {
		t.Fatalf("Max floats = %v, %v", m, ok)
	}
	if m, ok := Max[int](); ok || m != 0 {
		t.Fatalf("Max() = %d, %v", m, ok)
	}
}

func TestSortedKeysAndPairs(t *testing.T) {
	m := map[string]int{"b": 2, "a": 1, "c": 3}
	if got := SortedKeys(m); !reflect.DeepEqual(got, []string{"a", "b", "c"}) {
		t.Fatalf("SortedKeys = %v", got)
	}
	if got := SortedKeys(map[int]bool{}); got == nil || len(got) != 0 {
		t.Fatalf("SortedKeys(empty) = %#v", got)
	}
	want := []Pair[string, int]{{"a", 1}, {"b", 2}, {"c", 3}}
	if got := ToPairs(m); !reflect.DeepEqual(got, want) {
		t.Fatalf("ToPairs = %v", got)
	}
}

func TestPtr(t *testing.T) {
	p := Ptr(5)
	q := Ptr(5)
	if *p != 5 || p == q {
		t.Fatalf("Ptr must return independent pointers: %v %v", p, q)
	}
	*p = 6
	if *q != 5 {
		t.Fatal("pointers share storage")
	}
	if s := Ptr("x"); *s != "x" {
		t.Fatal("Ptr[string] wrong")
	}
}

func TestStack(t *testing.T) {
	var ints Stack[int]
	if _, ok := ints.Pop(); ok {
		t.Fatal("Pop on empty")
	}
	if _, ok := ints.Peek(); ok {
		t.Fatal("Peek on empty")
	}
	ints.Push(1)
	ints.Push(2)
	if v, ok := ints.Peek(); !ok || v != 2 || ints.Len() != 2 {
		t.Fatalf("Peek = %d, %v, Len = %d", v, ok, ints.Len())
	}
	if v, _ := ints.Pop(); v != 2 {
		t.Fatalf("Pop = %d", v)
	}

	var words Stack[string] // тот же тип стека для строк
	words.Push("x")
	words.Push(strings.Repeat("y", 2))
	if v, ok := words.Pop(); !ok || v != "yy" {
		t.Fatalf("Pop string = %q, %v", v, ok)
	}
}
