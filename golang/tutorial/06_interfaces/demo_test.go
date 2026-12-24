package interfaces

import (
	"fmt"
	"io"
	"strings"
)

// Интерфейс объявлен потребителем: функции нужен только метод Read.
func countBytes(r io.Reader) int {
	n, _ := io.Copy(io.Discard, r)
	return int(n)
}

func Example_implicitImplementation() {
	// *strings.Reader никогда не «объявлял», что реализует io.Reader.
	fmt.Println(countBytes(strings.NewReader("hello")))
	// Output: 5
}

type myErr struct{}

func (*myErr) Error() string { return "my error" }

// Ошибка: в интерфейс error попадает nil-УКАЗАТЕЛЬ типа *myErr.
func mayFailBuggy(fail bool) error {
	var e *myErr
	if fail {
		e = &myErr{}
	}
	return e
}

func mayFail(fail bool) error {
	if fail {
		return &myErr{}
	}
	return nil // явный nil
}

func Example_typedNilGotcha() {
	fmt.Println(mayFailBuggy(false) == nil, mayFail(false) == nil)
	// Output: false true
}

func Example_typeAssertion() {
	var x any = Circle{R: 1}
	if c, ok := x.(Circle); ok {
		fmt.Println("circle", c.R)
	}
	_, isRect := x.(Rect)
	fmt.Println(isRect)
	// Output:
	// circle 1
	// false
}

func Example_typeAssertionPanics() {
	defer func() { fmt.Println("recovered:", recover() != nil) }()
	var x any = "text"
	_ = x.(int) // без ok при несовпадении типа — паника
	// Output: recovered: true
}

func Example_typeSwitch() {
	for _, v := range []any{1, "a", 2.5, nil} {
		switch t := v.(type) {
		case int:
			fmt.Println("int", t+1)
		case string:
			fmt.Println("string", t+"!")
		case nil:
			fmt.Println("nil")
		default:
			fmt.Printf("other %T\n", t)
		}
	}
	// Output:
	// int 2
	// string a!
	// other float64
	// nil
}

type celsius float64

func (c celsius) String() string { return fmt.Sprintf("%.0f°", float64(c)) }

func Example_stringer() {
	fmt.Println(celsius(36.6), []celsius{1, 2})
	// Output: 37° [1° 2°]
}
