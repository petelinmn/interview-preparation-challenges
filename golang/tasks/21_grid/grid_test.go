package grid

import (
	"reflect"
	"strings"
	"testing"
)

func TestCountIslands(t *testing.T) {
	cases := []struct {
		name string
		g    []string
		want int
	}{
		{"empty", nil, 0},
		{"no land", []string{"000", "000"}, 0},
		{"one", []string{"111", "010"}, 1},
		{"diagonal is not connected", []string{"10", "01"}, 2},
		{"classic", []string{"11000", "11000", "00100", "00011"}, 3},
		{"single cell", []string{"1"}, 1},
	}
	for _, c := range cases {
		if got := CountIslands(c.g); got != c.want {
			t.Errorf("%s: got %d, want %d", c.name, got, c.want)
		}
	}
}

func toBytes(rows ...string) [][]byte {
	out := make([][]byte, len(rows))
	for i, r := range rows {
		out[i] = []byte(r)
	}
	return out
}

func TestFloodFill(t *testing.T) {
	g := toBytes("aab", "abb", "bba")
	FloodFill(g, 0, 0, 'x')
	want := toBytes("xxb", "xbb", "bba")
	if !reflect.DeepEqual(g, want) {
		t.Fatalf("got %q, want %q", g, want)
	}
}

func TestFloodFill_NoOpCases(t *testing.T) {
	g := toBytes("aa", "aa")
	FloodFill(g, 0, 0, 'a')
	FloodFill(g, -1, 0, 'x')
	FloodFill(g, 0, 5, 'x')
	if !reflect.DeepEqual(g, toBytes("aa", "aa")) {
		t.Fatalf("grid changed: %q", g)
	}
}

func TestFloodFill_HugeGridDoesNotOverflow(t *testing.T) {
	rows := make([]string, 1000)
	for i := range rows {
		rows[i] = strings.Repeat("a", 1000)
	}
	g := toBytes(rows...)
	FloodFill(g, 500, 500, 'z')
	if g[0][0] != 'z' || g[999][999] != 'z' {
		t.Fatal("fill did not reach the corners")
	}
}

func TestShortestPath(t *testing.T) {
	g := []string{
		"S.#.",
		".##.",
		"...E",
	}
	got, ok := ShortestPath(g)
	if !ok || got != 5 {
		t.Fatalf("got %d, %v", got, ok)
	}
}

func TestShortestPath_NoPathOrMissingEnds(t *testing.T) {
	if _, ok := ShortestPath([]string{"S#E"}); ok {
		t.Fatal("expected no path")
	}
	if _, ok := ShortestPath([]string{"S.."}); ok {
		t.Fatal("expected no E")
	}
	if _, ok := ShortestPath([]string{"..E"}); ok {
		t.Fatal("expected no S")
	}
	if _, ok := ShortestPath(nil); ok {
		t.Fatal("expected no path in empty grid")
	}
}

func TestShortestPath_PicksTheShorterRoute(t *testing.T) {
	g := []string{
		"S....",
		"####.",
		"E....",
	}
	if got, ok := ShortestPath(g); !ok || got != 10 {
		t.Fatalf("got %d, %v", got, ok)
	}
	g2 := []string{"S.E"}
	if got, ok := ShortestPath(g2); !ok || got != 2 {
		t.Fatalf("got %d, %v", got, ok)
	}
}

func TestNeighbors(t *testing.T) {
	g := []string{"abc", "def", "ghi"}
	if got := Neighbors(g, 1, 1); !reflect.DeepEqual(got, [][2]int{{0, 1}, {1, 2}, {2, 1}, {1, 0}}) {
		t.Fatalf("center: %v", got)
	}
	if got := Neighbors(g, 0, 0); !reflect.DeepEqual(got, [][2]int{{0, 1}, {1, 0}}) {
		t.Fatalf("corner: %v", got)
	}
	if got := Neighbors(nil, 0, 0); len(got) != 0 {
		t.Fatalf("empty: %v", got)
	}
}
