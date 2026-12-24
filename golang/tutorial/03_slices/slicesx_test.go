package slicesx

import (
	"slices"
	"testing"
)

func isEven(n int) bool { return n%2 == 0 }

func TestFilter(t *testing.T) {
	in := []int{1, 2, 3, 4, 5, 6}
	got := Filter(in, isEven)
	if !slices.Equal(got, []int{2, 4, 6}) {
		t.Fatalf("got %v", got)
	}
	if !slices.Equal(in, []int{1, 2, 3, 4, 5, 6}) {
		t.Fatalf("input mutated: %v", in)
	}
	if got := Filter([]int{1, 3}, isEven); got == nil || len(got) != 0 {
		t.Fatalf("nothing matches: got %#v, want empty non-nil", got)
	}
	if got := Filter(nil, isEven); got == nil || len(got) != 0 {
		t.Fatalf("nil input: got %#v, want empty non-nil", got)
	}
}

func TestChunk(t *testing.T) {
	in := []int{1, 2, 3, 4, 5}
	got := Chunk(in, 2)
	want := [][]int{{1, 2}, {3, 4}, {5}}
	if len(got) != len(want) {
		t.Fatalf("got %v", got)
	}
	for i := range want {
		if !slices.Equal(got[i], want[i]) {
			t.Fatalf("got %v, want %v", got, want)
		}
	}

	got[0][0] = 100
	if in[0] != 1 {
		t.Fatalf("chunks share memory with input: %v", in)
	}

	if got := Chunk(in, 10); len(got) != 1 || !slices.Equal(got[0], in) {
		t.Fatalf("size > len: got %v", got)
	}
	for _, size := range []int{0, -1} {
		if got := Chunk(in, size); len(got) != 0 {
			t.Fatalf("size %d: got %v, want empty", size, got)
		}
	}
	if got := Chunk(nil, 3); len(got) != 0 {
		t.Fatalf("nil: got %v", got)
	}
}

func TestDedup(t *testing.T) {
	if got := Dedup([]int{3, 1, 3, 2, 1}); !slices.Equal(got, []int{3, 1, 2}) {
		t.Fatalf("got %v", got)
	}
	if got := Dedup(nil); got == nil || len(got) != 0 {
		t.Fatalf("nil: got %#v, want empty non-nil", got)
	}
}

func TestRemoveAt(t *testing.T) {
	tests := []struct {
		in   []int
		i    int
		want []int
	}{
		{[]int{1, 2, 3}, 0, []int{2, 3}},
		{[]int{1, 2, 3}, 1, []int{1, 3}},
		{[]int{1, 2, 3}, 2, []int{1, 2}},
		{[]int{1, 2, 3}, 3, []int{1, 2, 3}},
		{[]int{1, 2, 3}, -1, []int{1, 2, 3}},
		{[]int{7}, 0, []int{}},
	}
	for _, tt := range tests {
		if got := RemoveAt(slices.Clone(tt.in), tt.i); !slices.Equal(got, tt.want) {
			t.Errorf("RemoveAt(%v, %d) = %v, want %v", tt.in, tt.i, got, tt.want)
		}
	}
}

func TestRotate(t *testing.T) {
	tests := []struct {
		k    int
		want []int
	}{
		{0, []int{1, 2, 3, 4, 5}},
		{2, []int{3, 4, 5, 1, 2}},
		{5, []int{1, 2, 3, 4, 5}},
		{7, []int{3, 4, 5, 1, 2}},
		{-1, []int{5, 1, 2, 3, 4}},
		{-6, []int{5, 1, 2, 3, 4}},
	}
	for _, tt := range tests {
		s := []int{1, 2, 3, 4, 5}
		Rotate(s, tt.k)
		if !slices.Equal(s, tt.want) {
			t.Errorf("Rotate(k=%d) = %v, want %v", tt.k, s, tt.want)
		}
	}
	var empty []int
	Rotate(empty, 3) // не должно паниковать
}
