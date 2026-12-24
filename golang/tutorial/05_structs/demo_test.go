package structs

import "fmt"

type counter struct{ n int }

func (c counter) incValue() { c.n++ } // меняет копию
func (c *counter) incPtr()  { c.n++ } // меняет оригинал

func Example_valueVersusPointerReceiver() {
	c := counter{}
	c.incValue()
	c.incValue()
	c.incPtr() // Go сам берёт адрес: (&c).incPtr()
	fmt.Println(c.n)
	// Output: 1
}

func Example_literalsAndComparison() {
	a := Rect{W: 1, H: 2}
	b := Rect{1, 2}
	p := &Rect{W: 5} // указатель на структуру, H = 0
	fmt.Println(a == b, p.W, p.H)
	fmt.Printf("%v %+v\n", a, a)
	// Output:
	// true 5 0
	// {1 2} {W:1 H:2}
}

type base struct{ ID int }

func (b base) Describe() string { return fmt.Sprintf("base #%d", b.ID) }

type derived struct {
	base
	Name string
}

func (d derived) Describe() string { return "derived " + d.base.Describe() }

func Example_embedding() {
	d := derived{base: base{ID: 7}, Name: "x"}
	fmt.Println(d.ID)         // поле продвинуто
	fmt.Println(d.Describe()) // метод внешнего типа затеняет встроенный
	// Output:
	// 7
	// derived base #7
}

func Example_anonymousStruct() {
	cfg := struct {
		Host string
		Port int
	}{"localhost", 8080}
	fmt.Printf("%+v\n", cfg)
	// Output: {Host:localhost Port:8080}
}

func Example_copyOnAssignment() {
	a := Rect{W: 1, H: 1}
	b := a // полная копия
	b.W = 100
	fmt.Println(a.W, b.W)
	// Output: 1 100
}
