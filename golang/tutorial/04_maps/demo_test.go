package mapsx

import (
	"fmt"
	"maps"
	"slices"
)

func Example_commaOk() {
	m := map[string]int{"a": 0}
	v, ok := m["a"]
	w, ok2 := m["z"]
	fmt.Println(v, ok, w, ok2)
	// Output: 0 true 0 false
}

func Example_nilMapWritePanics() {
	var m map[string]int
	fmt.Println(m["x"], len(m)) // чтение из nil-карты безопасно
	defer func() { fmt.Println("recovered:", recover()) }()
	m["x"] = 1
	// Output:
	// 0 0
	// recovered: assignment to entry in nil map
}

func Example_mapIsReference() {
	a := map[string]int{"x": 1}
	b := a // та же карта
	b["x"] = 2
	c := maps.Clone(a) // независимая копия
	c["x"] = 3
	fmt.Println(a["x"], b["x"], c["x"])
	// Output: 2 2 3
}

func Example_set() {
	seen := map[string]struct{}{}
	for _, w := range []string{"a", "b", "a"} {
		seen[w] = struct{}{}
	}
	_, hasA := seen["a"]
	_, hasZ := seen["z"]
	fmt.Println(len(seen), hasA, hasZ)
	// Output: 2 true false
}

type point struct{ X, Y int }

func Example_structKey() {
	visited := map[point]bool{{1, 2}: true}
	fmt.Println(visited[point{1, 2}], visited[point{2, 1}])
	// Output: true false
}

func Example_mapOfSlices() {
	groups := map[string][]int{}
	groups["even"] = append(groups["even"], 2) // ключа не было: append к nil-срезу
	groups["even"] = append(groups["even"], 4)
	fmt.Println(groups)
	// Output: map[even:[2 4]]
}

func Example_sortedIteration() {
	m := map[string]int{"b": 2, "c": 3, "a": 1}
	for _, k := range slices.Sorted(maps.Keys(m)) { // порядок обхода самой карты случаен
		fmt.Print(k, "=", m[k], " ")
	}
	fmt.Println()
	// Output: a=1 b=2 c=3
}

func Example_deleteAndClear() {
	m := map[string]int{"a": 1, "b": 2}
	delete(m, "a")
	delete(m, "missing") // не ошибка
	fmt.Println(len(m))
	clear(m) // Go 1.21+
	fmt.Println(len(m))
	// Output:
	// 1
	// 0
}
