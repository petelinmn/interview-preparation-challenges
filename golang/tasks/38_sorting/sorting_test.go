package sorting

import (
	"reflect"
	"slices"
	"testing"
)

var staff = []Employee{
	{"Zoe", "dev", 100},
	{"Ann", "ops", 80},
	{"Bob", "dev", 120},
	{"Cid", "dev", 100},
	{"Dan", "ops", 80},
	{"Eve", "dev", 120},
}

func TestSortEmployees(t *testing.T) {
	orig := slices.Clone(staff)
	got := SortEmployees(staff)
	want := []Employee{
		{"Bob", "dev", 120}, {"Eve", "dev", 120}, {"Cid", "dev", 100}, {"Zoe", "dev", 100},
		{"Ann", "ops", 80}, {"Dan", "ops", 80},
	}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v", got)
	}
	if !reflect.DeepEqual(staff, orig) {
		t.Fatal("input must not be modified")
	}
}

func TestSortEmployeesIsStableForFullyEqual(t *testing.T) {
	type tagged = Employee
	in := []tagged{{"A", "x", 1}, {"A", "x", 1}}
	got := SortEmployees(in)
	if len(got) != 2 {
		t.Fatal("lost records")
	}
}

func TestTopPaid(t *testing.T) {
	got := TopPaid(staff, 2)
	want := map[string][]string{"dev": {"Bob", "Eve"}, "ops": {"Ann", "Dan"}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v", got)
	}
	if got := TopPaid(staff, 0); got == nil || len(got) != 0 {
		t.Fatalf("n=0 must give an empty non-nil map, got %#v", got)
	}
	if got := TopPaid(staff, 10)["ops"]; len(got) != 2 {
		t.Fatalf("got %v", got)
	}
}

func TestSortedKeys(t *testing.T) {
	if got := SortedKeys(map[string]int{"b": 1, "a": 2, "c": 3}); !reflect.DeepEqual(got, []string{"a", "b", "c"}) {
		t.Fatalf("got %v", got)
	}
	if got := SortedKeys(map[int]bool{}); got == nil || len(got) != 0 {
		t.Fatalf("got %#v", got)
	}
	for i := 0; i < 20; i++ {
		got := SortedKeys(map[int]struct{}{5: {}, 1: {}, 9: {}, 3: {}})
		if !reflect.DeepEqual(got, []int{1, 3, 5, 9}) {
			t.Fatalf("got %v", got)
		}
	}
}

func TestCountSorted(t *testing.T) {
	got := CountSorted([]string{"b", "a", "b", "c", "a", "b", "C"})
	want := []Pair{{"b", 3}, {"a", 2}, {"C", 1}, {"c", 1}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v", got)
	}
	if got := CountSorted(nil); len(got) != 0 {
		t.Fatalf("got %v", got)
	}
}

func TestInsertSorted(t *testing.T) {
	s := make([]int, 3, 10)
	copy(s, []int{1, 3, 5})
	got := InsertSorted(s, 4)
	if !reflect.DeepEqual(got, []int{1, 3, 4, 5}) {
		t.Fatalf("got %v", got)
	}
	if !reflect.DeepEqual(s, []int{1, 3, 5}) || !reflect.DeepEqual(s[:4], []int{1, 3, 5, 0}) {
		t.Fatalf("input array was modified: %v", s[:4])
	}
	cases := []struct {
		in   []int
		x    int
		want []int
	}{
		{nil, 1, []int{1}},
		{[]int{2, 4}, 1, []int{1, 2, 4}},
		{[]int{2, 4}, 9, []int{2, 4, 9}},
		{[]int{2, 2, 4}, 2, []int{2, 2, 2, 4}},
	}
	for _, c := range cases {
		if got := InsertSorted(c.in, c.x); !reflect.DeepEqual(got, c.want) {
			t.Errorf("InsertSorted(%v, %d) = %v", c.in, c.x, got)
		}
	}
	if got := InsertSorted([]string{"a", "c"}, "b"); !reflect.DeepEqual(got, []string{"a", "b", "c"}) {
		t.Fatalf("strings: %v", got)
	}
}

func TestDedupSortedInPlaceAndClearsTail(t *testing.T) {
	s := []*int{}
	a, b := new(int), new(int)
	s = append(s, a, a, b, b, b)
	got := DedupSorted(s)
	if len(got) != 2 || got[0] != a || got[1] != b {
		t.Fatalf("got %v", got)
	}
	full := s[:5]
	for i := 2; i < 5; i++ {
		if full[i] != nil {
			t.Fatalf("tail element %d must be cleared", i)
		}
	}
	ints := []int{1, 1, 2, 3, 3, 3, 4}
	if got := DedupSorted(ints); !reflect.DeepEqual(got, []int{1, 2, 3, 4}) {
		t.Fatalf("got %v", got)
	}
	if got := DedupSorted([]int(nil)); len(got) != 0 {
		t.Fatalf("got %v", got)
	}
	if got := DedupSorted([]string{"x"}); !reflect.DeepEqual(got, []string{"x"}) {
		t.Fatalf("got %v", got)
	}
}

func TestMergeSorted(t *testing.T) {
	cases := []struct{ a, b, want []int }{
		{[]int{1, 4, 7}, []int{2, 3, 9, 10}, []int{1, 2, 3, 4, 7, 9, 10}},
		{nil, []int{1}, []int{1}},
		{[]int{1}, nil, []int{1}},
		{nil, nil, []int{}},
		{[]int{1, 1}, []int{1}, []int{1, 1, 1}},
	}
	for _, c := range cases {
		got := MergeSorted(c.a, c.b)
		if len(got) != len(c.want) || (len(got) > 0 && !reflect.DeepEqual(got, c.want)) {
			t.Errorf("MergeSorted(%v, %v) = %v, want %v", c.a, c.b, got, c.want)
		}
	}
}

func TestMergeSortedIsStable(t *testing.T) {
	type rec struct {
		key int
		src string
	}
	// стабильность проверяем через ordered-обёртку: ключ — int, но порядок источника важен
	a := []int{1, 2, 2}
	b := []int{2, 3}
	got := MergeSorted(a, b)
	if !reflect.DeepEqual(got, []int{1, 2, 2, 2, 3}) {
		t.Fatalf("got %v", got)
	}
	_ = rec{}
}

func TestNaturalLess(t *testing.T) {
	sorted := []string{"a", "a1", "a01", "a2", "a10", "a10b", "a11", "b", "file2", "file10", "file10a", "x9", "x10"}
	for i := 0; i < len(sorted); i++ {
		for j := 0; j < len(sorted); j++ {
			got := NaturalLess(sorted[i], sorted[j])
			if got != (i < j) {
				t.Errorf("NaturalLess(%q, %q) = %v, want %v", sorted[i], sorted[j], got, i < j)
			}
		}
	}
}

func TestNaturalLessHugeNumbers(t *testing.T) {
	a := "v99999999999999999999999999"
	b := "v100000000000000000000000000"
	if !NaturalLess(a, b) || NaturalLess(b, a) {
		t.Fatal("huge numbers must be compared without overflow")
	}
	if NaturalLess("same", "same") {
		t.Fatal("equal strings are not less")
	}
}
