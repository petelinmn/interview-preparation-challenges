package funcs

import "fmt"

func Example_closureCapturesVariable() {
	x := 1
	show := func() { fmt.Println(x) }
	x = 2 // замыкание видит изменение: захват по ссылке
	show()
	// Output: 2
}

func Example_loopVariablePerIteration() {
	var funcs []func() int
	for i := 0; i < 3; i++ {
		funcs = append(funcs, func() int { return i }) // Go 1.22+: i своя на каждой итерации
	}
	for _, f := range funcs {
		fmt.Print(f(), " ")
	}
	fmt.Println()
	// Output: 0 1 2
}

func Example_deferEvaluatesArgumentsImmediately() {
	x := 1
	defer fmt.Println("deferred sees", x) // x вычисляется сейчас
	x = 2
	fmt.Println("body sees", x)
	// Output:
	// body sees 2
	// deferred sees 1
}

func Example_deferChangesNamedResult() {
	f := func() (n int) {
		defer func() { n *= 10 }()
		return 4 // n = 4, затем defer умножает
	}
	fmt.Println(f())
	// Output: 40
}

func Example_methodValue() {
	srv := &Server{Host: "h", Port: 1}
	describe := func(s *Server) string { return fmt.Sprintf("%s:%d", s.Host, s.Port) }
	bound := func() string { return describe(srv) }
	srv.Port = 2
	fmt.Println(bound())
	// Output: h:2
}

func Example_variadicSpread() {
	nums := []int{1, 2, 3}
	fmt.Println(Sum(nums...), Sum(), Sum(4, 5))
	// Output: 6 0 9
}
