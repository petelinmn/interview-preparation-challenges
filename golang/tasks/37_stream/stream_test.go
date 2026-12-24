package stream

import (
	"math"
	"math/rand"
	"reflect"
	"slices"
	"testing"
)

func TestMedianBasics(t *testing.T) {
	m := NewMedian()
	if _, ok := m.Value(); ok {
		t.Fatal("empty median must report !ok")
	}
	steps := []struct{ add, want float64 }{
		{5, 5}, {15, 10}, {1, 5}, {3, 4}, {8, 5}, {7, 6}, {9, 7},
	}
	for _, s := range steps {
		m.Add(s.add)
		if v, ok := m.Value(); !ok || math.Abs(v-s.want) > 1e-9 {
			t.Fatalf("after adding %v: got %v, want %v", s.add, v, s.want)
		}
	}
}

func TestMedianIgnoresNaNAndHandlesDuplicates(t *testing.T) {
	m := NewMedian()
	m.Add(math.NaN())
	if _, ok := m.Value(); ok {
		t.Fatal("NaN must be ignored")
	}
	for i := 0; i < 5; i++ {
		m.Add(2)
	}
	m.Add(math.NaN())
	if v, _ := m.Value(); v != 2 {
		t.Fatalf("got %v", v)
	}
}

func TestMedianMatchesNaive(t *testing.T) {
	r := rand.New(rand.NewSource(1))
	m := NewMedian()
	var all []float64
	for i := 0; i < 2000; i++ {
		x := float64(r.Intn(200) - 100)
		all = append(all, x)
		m.Add(x)
		sorted := slices.Clone(all)
		slices.Sort(sorted)
		var want float64
		if n := len(sorted); n%2 == 1 {
			want = sorted[n/2]
		} else {
			want = (sorted[n/2-1] + sorted[n/2]) / 2
		}
		if v, _ := m.Value(); v != want {
			t.Fatalf("n=%d: got %v, want %v", len(all), v, want)
		}
	}
}

func TestMedianIsFast(t *testing.T) {
	m := NewMedian()
	for i := 0; i < 200000; i++ {
		m.Add(float64(i % 977))
	}
	if _, ok := m.Value(); !ok {
		t.Fatal("no value")
	}
}

func TestTopKKeepsLargestInDescendingOrder(t *testing.T) {
	tk := NewTopK(3, func(a, b int) bool { return a < b })
	for _, x := range []int{5, 1, 9, 3, 7, 9, 2, 8} {
		tk.Add(x)
	}
	if got := tk.Items(); !reflect.DeepEqual(got, []int{9, 9, 8}) {
		t.Fatalf("got %v", got)
	}
}

func TestTopKFewerThanK(t *testing.T) {
	tk := NewTopK(5, func(a, b string) bool { return len(a) < len(b) })
	tk.Add("aaa")
	tk.Add("a")
	got := tk.Items()
	if !reflect.DeepEqual(got, []string{"aaa", "a"}) {
		t.Fatalf("got %v", got)
	}
}

func TestTopKZeroAndNegative(t *testing.T) {
	for _, k := range []int{0, -3} {
		tk := NewTopK(k, func(a, b int) bool { return a < b })
		tk.Add(1)
		if len(tk.Items()) != 0 {
			t.Fatalf("k=%d must stay empty", k)
		}
	}
}

func TestTopKItemsDoesNotChangeState(t *testing.T) {
	tk := NewTopK(2, func(a, b int) bool { return a < b })
	tk.Add(1)
	tk.Add(2)
	_ = tk.Items()
	tk.Add(3)
	if got := tk.Items(); !reflect.DeepEqual(got, []int{3, 2}) {
		t.Fatalf("got %v", got)
	}
}

func TestTopKStructs(t *testing.T) {
	type player struct {
		name  string
		score int
	}
	tk := NewTopK(2, func(a, b player) bool { return a.score < b.score })
	for _, p := range []player{{"a", 5}, {"b", 9}, {"c", 7}, {"d", 1}} {
		tk.Add(p)
	}
	got := tk.Items()
	if got[0].name != "b" || got[1].name != "c" {
		t.Fatalf("got %v", got)
	}
}

func TestTopKMatchesNaive(t *testing.T) {
	r := rand.New(rand.NewSource(2))
	tk := NewTopK(10, func(a, b int) bool { return a < b })
	var all []int
	for i := 0; i < 5000; i++ {
		x := r.Intn(1000)
		all = append(all, x)
		tk.Add(x)
	}
	slices.SortFunc(all, func(a, b int) int { return b - a })
	if got := tk.Items(); !reflect.DeepEqual(got, all[:10]) {
		t.Fatalf("got %v want %v", got, all[:10])
	}
}

func TestWindowAvg(t *testing.T) {
	w := NewWindowAvg(3)
	want := []float64{1, 1.5, 2, 3, 4}
	for i, x := range []float64{1, 2, 3, 4, 5} {
		if got := w.Add(x); math.Abs(got-want[i]) > 1e-9 {
			t.Fatalf("step %d: got %v, want %v", i, got, want[i])
		}
	}
}

func TestWindowAvgSizeBelowOne(t *testing.T) {
	w := NewWindowAvg(0)
	w.Add(5)
	if got := w.Add(7); got != 7 {
		t.Fatalf("got %v", got)
	}
}

func TestWindowAvgDoesNotDrift(t *testing.T) {
	w := NewWindowAvg(4)
	var last float64
	for i := 0; i < 100000; i++ {
		last = w.Add(0.1)
		if i == 50000 {
			w.Add(1e12)
			w.Add(1e12)
			w.Add(1e12)
			w.Add(1e12)
		}
	}
	if math.Abs(last-0.1) > 1e-9 {
		t.Fatalf("drift: got %v", last)
	}
}
