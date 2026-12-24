package pointers

import "fmt"

func modifyCopy(n int) { n = 100 }
func modifyPtr(n *int) { *n = 100 }

func Example_passByValue() {
	a, b := 1, 1
	modifyCopy(a)
	modifyPtr(&b)
	fmt.Println(a, b)
	// Output: 1 100
}

func Example_rangeCopiesElements() {
	items := []Item{{"a", 10}, {"b", 20}}
	for _, it := range items {
		it.Price = 0 // меняется копия
	}
	fmt.Println(items)
	for i := range items {
		items[i].Price = 0
	}
	fmt.Println(items)
	// Output:
	// [{a 10} {b 20}]
	// [{a 0} {b 0}]
}

func Example_structCopySharesSlice() {
	a := Config{Tags: []string{"x"}}
	b := a // копия полей, но срез общий
	b.Tags[0] = "changed"
	fmt.Println(a.Tags[0])
	// Output: changed
}

func Example_nilPointerPanics() {
	defer func() { fmt.Println("recovered:", recover()) }()
	var p *Item
	fmt.Println(p == nil)
	_ = p.Name // разыменование nil
	// Output:
	// true
	// recovered: runtime error: invalid memory address or nil pointer dereference
}

func Example_pointerToLocalIsSafe() {
	newCounter := func() *int {
		n := 42 // переменная «убегает» в кучу, GC управляет временем жизни
		return &n
	}
	p := newCounter()
	*p++
	fmt.Println(*p)
	// Output: 43
}

func Example_appendInvalidatesElementPointer() {
	s := []int{1} // cap == 1
	p := &s[0]
	s = append(s, 2) // не хватило места: новый массив
	*p = 100         // меняем старый массив
	fmt.Println(s[0])
	// Output: 1
}

func Example_newAndComposite() {
	p1 := new(Item) // указатель на нулевой Item
	p2 := &Item{Name: "x", Price: 5}
	p1.Price = 1 // (*p1).Price = 1
	fmt.Println(*p1, *p2)
	// Output: { 1} {x 5}
}
