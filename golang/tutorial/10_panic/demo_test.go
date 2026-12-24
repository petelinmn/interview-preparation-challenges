package safe

import (
	"fmt"
	"runtime"
)

func Example_recoverOnlyInDefer() {
	func() {
		defer func() {
			fmt.Println("recovered:", recover())
		}()
		panic("boom")
	}()
	fmt.Println("program continues")
	// Output:
	// recovered: boom
	// program continues
}

func Example_deferRunsDuringPanic() {
	func() {
		defer fmt.Println("cleanup runs")
		defer func() { recover() }()
		panic("x")
	}()
	// Output: cleanup runs
}

func Example_runtimeErrors() {
	catch := func(f func()) {
		defer func() {
			r := recover()
			_, isRuntime := r.(runtime.Error)
			fmt.Println(r, isRuntime)
		}()
		f()
	}
	s := []int{1, 2, 3}
	i := 5
	catch(func() { _ = s[i] })
	catch(func() { var p *struct{ X int }; _ = p.X })
	catch(func() { panic("custom") })
	// Output:
	// runtime error: index out of range [5] with length 3 true
	// runtime error: invalid memory address or nil pointer dereference true
	// custom false
}

func Example_rePanic() {
	defer func() { fmt.Println("outer got:", recover()) }()
	func() {
		defer func() {
			if r := recover(); r != nil {
				fmt.Println("inner saw:", r)
				panic(fmt.Sprintf("re-panic: %v", r)) // можно продолжить раскрутку
			}
		}()
		panic("first")
	}()
	// Output:
	// inner saw: first
	// outer got: re-panic: first
}
