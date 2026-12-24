package generics

import (
	"cmp"
	"fmt"
)

// Number — ограничение-объединение; ~ включает определённые на их основе типы.
type Number interface {
	~int | ~int64 | ~float64
}

func SumOf[T Number](xs []T) T {
	var total T
	for _, x := range xs {
		total += x
	}
	return total
}

type celsius float64

func Example_constraintUnion() {
	fmt.Println(SumOf([]int{1, 2, 3}), SumOf([]celsius{1.5, 2.5}))
	// Output: 6 4
}

func Example_typeInference() {
	// Типы T и U выведены компилятором: явно писать не нужно.
	lengths := Map([]string{"go", "rust"}, func(s string) int { return len(s) })
	fmt.Println(lengths)
	// Output: [2 4]
}

func Example_explicitTypeArgument() {
	// Вывести T нельзя (аргументов нет), поэтому указываем явно.
	_, ok := Max[float64]()
	fmt.Println(ok)
	// Output: false
}

func Example_zeroValue() {
	var s Stack[string]
	v, ok := s.Pop()
	fmt.Printf("%q %v\n", v, ok)
	// Output: "" false
}

func Example_cmpPackage() {
	fmt.Println(cmp.Compare(1, 2), cmp.Compare("b", "a"), cmp.Compare(3, 3))
	fmt.Println(min(3, 1, 2), max(2.5, 1))
	// Output:
	// -1 1 0
	// 1 2.5
}
