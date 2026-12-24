package channels

import (
	"fmt"
	"time"
)

func Example_unbufferedHandshake() {
	ch := make(chan string)
	go func() { ch <- "ping" }()
	fmt.Println(<-ch)
	// Output: ping
}

func Example_bufferedChannel() {
	ch := make(chan int, 2)
	ch <- 1
	ch <- 2 // не блокируется: есть место в буфере
	fmt.Println(len(ch), cap(ch))
	close(ch)
	for v := range ch { // range дочитывает буфер и завершается после close
		fmt.Print(v, " ")
	}
	fmt.Println()
	// Output:
	// 2 2
	// 1 2
}

func Example_closedChannel() {
	ch := make(chan int, 1)
	ch <- 5
	close(ch)
	v1, ok1 := <-ch
	v2, ok2 := <-ch // закрытый и пустой: нулевое значение и false
	fmt.Println(v1, ok1, v2, ok2)
	// Output: 5 true 0 false
}

func Example_sendOnClosedPanics() {
	defer func() { fmt.Println("recovered:", recover()) }()
	ch := make(chan int, 1)
	close(ch)
	ch <- 1
	// Output: recovered: send on closed channel
}

func Example_selectDefault() {
	ch := make(chan int)
	select {
	case v := <-ch:
		fmt.Println("got", v)
	default: // никто не отправил: не блокируемся
		fmt.Println("nothing ready")
	}
	// Output: nothing ready
}

func Example_selectTimeout() {
	ch := make(chan int) // никто не пишет
	select {
	case v := <-ch:
		fmt.Println("got", v)
	case <-time.After(10 * time.Millisecond):
		fmt.Println("timeout")
	}
	// Output: timeout
}

func Example_directionalTypes() {
	producer := func() <-chan int { // снаружи можно только читать
		out := make(chan int, 1)
		out <- 42
		close(out)
		return out
	}
	fmt.Println(<-producer())
	// Output: 42
}
