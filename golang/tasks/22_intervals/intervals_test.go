package intervals

import (
	"errors"
	"reflect"
	"testing"
)

func iv(pairs ...int) []Interval {
	var out []Interval
	for i := 0; i < len(pairs); i += 2 {
		out = append(out, Interval{pairs[i], pairs[i+1]})
	}
	return out
}

func TestMerge(t *testing.T) {
	cases := []struct {
		name     string
		in, want []Interval
	}{
		{"overlap and touch", iv(1, 3, 2, 6, 8, 10, 6, 7), iv(1, 7, 8, 10)},
		{"nested and unsorted", iv(5, 6, 1, 10, 2, 3), iv(1, 10)},
		{"disjoint", iv(5, 6, 1, 2), iv(1, 2, 5, 6)},
		{"single", iv(1, 2), iv(1, 2)},
		{"empty", nil, nil},
	}
	for _, c := range cases {
		got, err := Merge(c.in)
		if err != nil || !reflect.DeepEqual(got, c.want) {
			t.Errorf("%s: got %v, %v; want %v", c.name, got, err, c.want)
		}
	}
}

func TestMerge_DoesNotMutateInput(t *testing.T) {
	in := iv(5, 6, 1, 2)
	_, _ = Merge(in)
	if !reflect.DeepEqual(in, iv(5, 6, 1, 2)) {
		t.Fatalf("input changed: %v", in)
	}
}

func TestMerge_InvalidInterval(t *testing.T) {
	for _, bad := range []Interval{{3, 3}, {5, 1}} {
		if _, err := Merge([]Interval{bad}); !errors.Is(err, ErrInvalid) {
			t.Errorf("%v: err = %v", bad, err)
		}
	}
}

func TestFreeSlots(t *testing.T) {
	cases := []struct {
		name  string
		busy  []Interval
		start int
		end   int
		want  []Interval
	}{
		{"between", iv(10, 12, 14, 15), 9, 18, iv(9, 10, 12, 14, 15, 18)},
		{"unsorted overlapping", iv(14, 16, 10, 15, 11, 12), 9, 18, iv(9, 10, 16, 18)},
		{"no busy", nil, 9, 18, iv(9, 18)},
		{"fully busy", iv(0, 24), 9, 18, nil},
		{"outside the day", iv(0, 5, 20, 22), 9, 18, iv(9, 18)},
		{"touching edges", iv(9, 12, 12, 18), 9, 18, nil},
		{"busy past the end", iv(15, 30), 9, 18, iv(9, 15)},
	}
	for _, c := range cases {
		got, err := FreeSlots(c.busy, c.start, c.end)
		if err != nil || !reflect.DeepEqual(got, c.want) {
			t.Errorf("%s: got %v, %v; want %v", c.name, got, err, c.want)
		}
	}
}

func TestFreeSlots_InvalidDay(t *testing.T) {
	if _, err := FreeSlots(nil, 5, 5); !errors.Is(err, ErrInvalid) {
		t.Fatalf("err = %v", err)
	}
}

func TestMaxOverlap(t *testing.T) {
	cases := []struct {
		in   []Interval
		want int
	}{
		{nil, 0},
		{iv(0, 30, 5, 10, 15, 20), 2},
		{iv(1, 5, 2, 6, 3, 7, 6, 9), 3},
		{iv(1, 3, 3, 5), 1},
		{iv(1, 10), 1},
	}
	for _, c := range cases {
		got, err := MaxOverlap(c.in)
		if err != nil || got != c.want {
			t.Errorf("%v: got %d, %v; want %d", c.in, got, err, c.want)
		}
	}
	if _, err := MaxOverlap(iv(2, 2)); !errors.Is(err, ErrInvalid) {
		t.Fatalf("err = %v", err)
	}
}

func TestInsert(t *testing.T) {
	base := iv(1, 3, 6, 9)
	cases := []struct {
		name string
		add  Interval
		want []Interval
	}{
		{"middle gap", Interval{4, 5}, iv(1, 3, 4, 5, 6, 9)},
		{"merge two", Interval{2, 7}, iv(1, 9)},
		{"touching left", Interval{3, 4}, iv(1, 4, 6, 9)},
		{"before all", Interval{-5, -1}, iv(-5, -1, 1, 3, 6, 9)},
		{"after all", Interval{10, 12}, iv(1, 3, 6, 9, 10, 12)},
		{"covers all", Interval{0, 20}, iv(0, 20)},
	}
	for _, c := range cases {
		got, err := Insert(base, c.add)
		if err != nil || !reflect.DeepEqual(got, c.want) {
			t.Errorf("%s: got %v, %v; want %v", c.name, got, err, c.want)
		}
	}
	if !reflect.DeepEqual(base, iv(1, 3, 6, 9)) {
		t.Fatalf("input changed: %v", base)
	}
	if got, _ := Insert(nil, Interval{1, 2}); !reflect.DeepEqual(got, iv(1, 2)) {
		t.Fatalf("insert into empty: %v", got)
	}
	if _, err := Insert(base, Interval{3, 3}); !errors.Is(err, ErrInvalid) {
		t.Fatalf("err = %v", err)
	}
}
