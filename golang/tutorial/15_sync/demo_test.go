package syncx

import (
	"fmt"
	"sync"
	"sync/atomic"
)

func Example_mutexProtectsCounter() {
	var mu sync.Mutex
	n := 0
	var wg sync.WaitGroup
	for i := 0; i < 100; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			mu.Lock()
			defer mu.Unlock()
			n++
		}()
	}
	wg.Wait()
	fmt.Println(n)
	// Output: 100
}

func Example_atomic() {
	var n atomic.Int64
	var wg sync.WaitGroup
	for i := 0; i < 100; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			n.Add(2)
		}()
	}
	wg.Wait()
	fmt.Println(n.Load(), n.CompareAndSwap(200, 1), n.Load())
	// Output: 200 true 1
}

func Example_onceRunsOnce() {
	var once sync.Once
	var wg sync.WaitGroup
	for i := 0; i < 5; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			once.Do(func() { fmt.Println("init") })
		}()
	}
	wg.Wait()
	// Output: init
}

func Example_onceValue() {
	expensive := sync.OnceValue(func() int {
		fmt.Println("computing")
		return 42
	})
	fmt.Println(expensive(), expensive())
	// Output:
	// computing
	// 42 42
}

func Example_copyUnderLock() {
	var mu sync.Mutex
	data := map[string]int{"a": 1}
	snapshot := func() map[string]int {
		mu.Lock()
		defer mu.Unlock()
		cp := make(map[string]int, len(data))
		for k, v := range data {
			cp[k] = v
		}
		return cp // отдаём копию, а не внутреннюю карту
	}
	s := snapshot()
	s["a"] = 100
	fmt.Println(data["a"])
	// Output: 1
}
