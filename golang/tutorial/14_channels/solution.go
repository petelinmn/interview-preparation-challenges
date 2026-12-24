//go:build solution

package channels

import (
	"sync"
	"time"
)

func Generate(n int) <-chan int {
	out := make(chan int)
	go func() {
		defer close(out)
		for i := 0; i < n; i++ {
			out <- i
		}
	}()
	return out
}

func Square(in <-chan int) <-chan int {
	out := make(chan int)
	go func() {
		defer close(out)
		for v := range in {
			out <- v * v
		}
	}()
	return out
}

func Merge(chans ...<-chan int) <-chan int {
	out := make(chan int)
	var wg sync.WaitGroup
	for _, c := range chans {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for v := range c {
				out <- v
			}
		}()
	}
	// Закрыть out можно только когда все пересылающие горутины закончили,
	// поэтому закрытие делает отдельная горутина после wg.Wait().
	go func() {
		wg.Wait()
		close(out)
	}()
	return out
}

func Collect(in <-chan int) []int {
	out := []int{}
	for v := range in {
		out = append(out, v)
	}
	return out
}

func RecvTimeout(ch <-chan int, d time.Duration) (int, bool) {
	select {
	case v, ok := <-ch:
		return v, ok // ok == false: канал закрыт
	case <-time.After(d):
		return 0, false
	}
}

// Разбор. Буфер len(fs) гарантирует, что каждая функция сможет положить
// результат и завершиться, даже когда читателя уже нет. С небуферизованным
// каналом все, кроме победителя, зависли бы навсегда: утечка горутин.
func FirstOf(fs ...func() int) int {
	if len(fs) == 0 {
		return 0
	}
	results := make(chan int, len(fs))
	for _, f := range fs {
		go func() { results <- f() }()
	}
	return <-results
}
