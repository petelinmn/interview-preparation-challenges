package basics

import "fmt"

// Примеры ниже запускаются командой go test -v -run Example ./tutorial/01_basics.
// Комментарий // Output: проверяется: если вывод изменится, пример упадёт.

func Example_zeroValues() {
	var i int
	var s string
	var b bool
	var p *int
	var sl []int
	fmt.Println(i, s == "", b, p == nil, sl == nil, len(sl))
	// Output: 0 true false true true 0
}

func Example_shortDeclaration() {
	x, y := 1, 2
	x, z := 10, 3 // x присваивается, z новая
	fmt.Println(x, y, z)
	// Output: 10 2 3
}

func Example_multipleReturns() {
	q, r, err := DivMod(17, 5)
	fmt.Println(q, r, err)
	_, _, err = DivMod(1, 0)
	fmt.Println(err)
	// Output:
	// 3 2 <nil>
	// divide by zero
}

type level int

const (
	debug level = iota // 0
	info               // 1
	warn               // 2
)

const (
	_  = iota // пропускаем 0
	KB = 1 << (10 * iota)
	MB
)

func Example_iota() {
	fmt.Println(debug, info, warn)
	fmt.Println(KB, MB)
	// Output:
	// 0 1 2
	// 1024 1048576
}

func Example_deferOrder() {
	for i := 1; i <= 3; i++ {
		defer fmt.Println("deferred", i)
	}
	fmt.Println("body")
	// Output:
	// body
	// deferred 3
	// deferred 2
	// deferred 1
}

func Example_switchNoFallthrough() {
	for _, n := range []int{1, 2, 3} {
		switch n {
		case 1:
			fmt.Println("one")
		case 2, 3: // несколько значений в одной ветке
			fmt.Println("two or three")
		}
	}
	// Output:
	// one
	// two or three
	// two or three
}
