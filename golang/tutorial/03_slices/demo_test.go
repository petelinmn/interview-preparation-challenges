package slicesx

import (
	"fmt"
	"slices"
)

func Example_lenCap() {
	s := make([]int, 2, 10)
	fmt.Println(len(s), cap(s))
	s = append(s, 1, 2, 3)
	fmt.Println(len(s), cap(s), s)
	// Output:
	// 2 10
	// 5 10 [0 0 1 2 3]
}

// Ловушка: два append к одному срезу с запасом ёмкости пишут в одно место.
func Example_appendAliasing() {
	a := make([]int, 3, 10)
	b := append(a, 4)
	c := append(a, 5)
	fmt.Println(b[3], c[3]) // оба 5: b и c делят массив
	// Output: 5 5
}

func Example_subsliceSharesMemory() {
	s := []int{1, 2, 3, 4, 5}
	t := s[1:3]
	t[0] = 99
	fmt.Println(s, len(t), cap(t))

	u := slices.Clone(s[1:3]) // независимая копия
	u[0] = -1
	fmt.Println(s[1])
	// Output:
	// [1 99 3 4 5] 2 4
	// 99
}

func Example_fullSliceExpression() {
	s := []int{1, 2, 3, 4, 5}
	t := s[1:3:3] // ёмкость ограничена: cap(t) == 2
	t = append(t, 100)
	fmt.Println(s, t) // append не затронул s
	// Output: [1 2 3 4 5] [2 3 100]
}

func Example_nilVersusEmpty() {
	var a []int
	b := []int{}
	fmt.Println(a == nil, b == nil, len(a), len(b))
	a = append(a, 1) // append работает на nil-срезе
	fmt.Println(a)
	// Output:
	// true false 0 0
	// [1]
}

func Example_functionCannotGrowCallersSlice() {
	grow := func(s []int) { s = append(s, 1) } // изменит только локальную копию заголовка
	set := func(s []int) { s[0] = 42 }         // а элементы общие

	s := make([]int, 1, 5)
	grow(s)
	set(s)
	fmt.Println(len(s), s)
	// Output: 1 [42]
}

func Example_slicesPackage() {
	s := []int{3, 1, 2}
	slices.Sort(s)
	i, found := slices.BinarySearch(s, 2)
	fmt.Println(s, slices.Contains(s, 5), slices.Index(s, 3), i, found, slices.Max(s))
	// Output: [1 2 3] false 2 1 true 3
}
