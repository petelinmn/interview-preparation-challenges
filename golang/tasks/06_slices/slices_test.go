package sliceutil

import (
	"errors"
	"reflect"
	"testing"
)

func TestRemoveAt(t *testing.T) {
	src := []int{1, 2, 3, 4, 5}

	got, err := RemoveAt(src, 2)

	if err != nil || !reflect.DeepEqual(got, []int{1, 2, 4, 5}) {
		t.Fatalf("got %v, %v", got, err)
	}
	if !reflect.DeepEqual(src, []int{1, 2, 3, 4, 5}) {
		t.Fatalf("source was modified: %v", src)
	}
	got[0] = 99
	if src[0] != 1 {
		t.Fatal("result shares the backing array with the source")
	}
}

func TestRemoveAt_Edges(t *testing.T) {
	first, _ := RemoveAt([]string{"a", "b", "c"}, 0)
	last, _ := RemoveAt([]string{"a", "b", "c"}, 2)
	only, _ := RemoveAt([]string{"a"}, 0)

	if !reflect.DeepEqual(first, []string{"b", "c"}) || !reflect.DeepEqual(last, []string{"a", "b"}) || len(only) != 0 {
		t.Fatalf("first=%v last=%v only=%v", first, last, only)
	}
	for _, i := range []int{-1, 3, 100} {
		got, err := RemoveAt([]string{"a", "b", "c"}, i)
		if !errors.Is(err, ErrIndex) || got != nil {
			t.Fatalf("i=%d: got %v, %v", i, got, err)
		}
	}
	if _, err := RemoveAt([]int(nil), 0); !errors.Is(err, ErrIndex) {
		t.Fatalf("nil slice: %v", err)
	}
}

func TestFilterInPlace(t *testing.T) {
	s := []int{1, 2, 3, 4, 5, 6}

	got := FilterInPlace(s, func(v int) bool { return v%2 == 0 })

	if !reflect.DeepEqual(got, []int{2, 4, 6}) {
		t.Fatalf("got %v", got)
	}
	if &got[0] != &s[0] {
		t.Fatal("must reuse the same backing array")
	}
}

func TestFilterInPlace_ClearsTail(t *testing.T) {
	a, b, c := 1, 2, 3
	s := []*int{&a, &b, &c}

	got := FilterInPlace(s, func(p *int) bool { return *p != 2 })

	if len(got) != 2 || got[0] != &a || got[1] != &c {
		t.Fatalf("got %v", got)
	}
	if s[2] != nil {
		t.Fatal("tail element still references the removed pointer (GC leak)")
	}
}

func TestFilterInPlace_AllOrNone(t *testing.T) {
	if got := FilterInPlace([]int{1, 2, 3}, func(int) bool { return true }); len(got) != 3 {
		t.Fatalf("keep all: %v", got)
	}
	if got := FilterInPlace([]int{1, 2, 3}, func(int) bool { return false }); len(got) != 0 {
		t.Fatalf("keep none: %v", got)
	}
	if got := FilterInPlace([]int(nil), func(int) bool { return true }); len(got) != 0 {
		t.Fatalf("nil: %v", got)
	}
}

func TestChunk(t *testing.T) {
	got := Chunk([]int{1, 2, 3, 4, 5, 6, 7}, 3)
	want := [][]int{{1, 2, 3}, {4, 5, 6}, {7}}
	if !reflect.DeepEqual(got, want) {
		t.Fatalf("got %v, want %v", got, want)
	}
	if len(Chunk([]int{}, 3)) != 0 || len(Chunk([]int(nil), 3)) != 0 {
		t.Fatal("empty input must give an empty result")
	}
	if got := Chunk([]int{1, 2}, 10); !reflect.DeepEqual(got, [][]int{{1, 2}}) {
		t.Fatalf("size larger than slice: %v", got)
	}
}

func TestChunk_AppendDoesNotCorruptNeighbour(t *testing.T) {
	s := []int{1, 2, 3, 4, 5, 6}
	chunks := Chunk(s, 3)

	chunks[0] = append(chunks[0], 99)

	if !reflect.DeepEqual(chunks[1], []int{4, 5, 6}) || s[3] != 4 {
		t.Fatalf("append wrote into the next chunk: s=%v chunks=%v", s, chunks)
	}
	for i, c := range chunks[1:] {
		if cap(c) != len(c) {
			t.Fatalf("chunk %d: cap=%d len=%d, want equal", i+1, cap(c), len(c))
		}
	}
}

func TestChunk_InvalidSizePanics(t *testing.T) {
	for _, size := range []int{0, -1} {
		func() {
			defer func() {
				if recover() == nil {
					t.Fatalf("size=%d: expected panic", size)
				}
			}()
			Chunk([]int{1}, size)
		}()
	}
}

func TestDedup(t *testing.T) {
	src := []string{"b", "a", "b", "c", "a", "c"}

	got := Dedup(src)

	if !reflect.DeepEqual(got, []string{"b", "a", "c"}) {
		t.Fatalf("got %v", got)
	}
	if !reflect.DeepEqual(src, []string{"b", "a", "b", "c", "a", "c"}) {
		t.Fatalf("source modified: %v", src)
	}
	if len(Dedup([]int(nil))) != 0 {
		t.Fatal("nil must give empty")
	}
}
