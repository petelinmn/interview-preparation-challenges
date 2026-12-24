package iterators

import (
	"fmt"
	"iter"
	"maps"
	"slices"
	"strings"
)

func Example_rangeOverInt() {
	for i := range 3 {
		fmt.Print(i, " ")
	}
	fmt.Println()
	// Output: 0 1 2
}

func Example_rangeOverFunc() {
	words := func(yield func(string) bool) {
		for _, w := range []string{"go", "is", "fun"} {
			if !yield(w) {
				return
			}
		}
	}
	for w := range words {
		if w == "fun" {
			break // yield вернёт false, итератор завершится
		}
		fmt.Print(w, " ")
	}
	fmt.Println()
	// Output: go is
}

func Example_stdlibIterators() {
	m := map[string]int{"b": 2, "a": 1, "c": 3}
	keys := slices.Sorted(maps.Keys(m)) // порядок самой карты случаен
	fmt.Println(keys)

	for i, v := range slices.All([]string{"x", "y"}) {
		fmt.Print(i, "=", v, ";")
	}
	fmt.Println()

	for part := range strings.SplitSeq("a,b,c", ",") {
		fmt.Print(part, ";")
	}
	fmt.Println()
	// Output:
	// [a b c]
	// 0=x;1=y;
	// a;b;c;
}

func Example_pull() {
	next, stop := iter.Pull(Count(3))
	defer stop() // обязательно
	a, ok1 := next()
	b, ok2 := next()
	fmt.Println(a, ok1, b, ok2)
	// Output: 0 true 1 true
}

func Example_collect() {
	fmt.Println(slices.Collect(Count(4)))
	fmt.Println(slices.Collect(maps.Values(map[string]int{"k": 7})))
	// Output:
	// [0 1 2 3]
	// [7]
}
