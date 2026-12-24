package goroutines

import (
	"fmt"
	"sync"
)

func Example_waitGroup() {
	results := make([]int, 5)
	var wg sync.WaitGroup
	for i := 0; i < 5; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			results[i] = i * i // каждая горутина пишет в свой элемент
		}()
	}
	wg.Wait()
	fmt.Println(results)
	// Output: [0 1 4 9 16]
}

func Example_wgGoShortcut() {
	var wg sync.WaitGroup
	var mu sync.Mutex
	total := 0
	for i := 1; i <= 10; i++ {
		wg.Go(func() { // Go 1.25: Add(1) и Done() делаются сами
			mu.Lock()
			total += i
			mu.Unlock()
		})
	}
	wg.Wait()
	fmt.Println(total)
	// Output: 55
}

func Example_withoutWaitingMainExits() {
	// Без wg.Wait() или канала горутина могла бы не успеть выполниться:
	// когда функция/программа заканчивается, фоновые горутины не ждут.
	done := make(chan struct{})
	go func() {
		defer close(done)
		fmt.Println("goroutine finished")
	}()
	<-done // ждём явно
	// Output: goroutine finished
}

func Example_resultThroughChannel() {
	ch := make(chan string)
	go func() { ch <- "result" }()
	fmt.Println(<-ch) // получение блокируется, пока горутина не отправит
	// Output: result
}
