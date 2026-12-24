//go:build solution

package pipeline

import (
	"context"
	"sort"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 26. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужен ли порядок, останавливается ли конвейер на
// первой ошибке, размеры буферов, обратное давление.
//
// Разбор.
//   - Закрывает канал только отправитель. Если отправителей несколько (воркеры
//     Map), закрывает отдельная горутина после wg.Wait().
//   - Любая отправка и чтение идут через select с ctx.Done(): без этого при
//     отмене горутина навсегда застрянет на отправке в канал, который никто не
//     читает — утечка.
//   - Index присваивается единственной горутиной-раздатчиком в порядке чтения
//     входа, поэтому воркеры не гоняются за счётчиком.
//   - Ordered хранит map[index]Result «опередивших» и выпускает подряд
//     идущие. Если вход закрыт, а нужный индекс так и не пришёл, оставшиеся
//     выдаются по возрастанию — лучше отдать данные, чем зависнуть.
//   - Collect при первой ошибке возвращается СРАЗУ, но продолжает дренировать
//     вход в отдельной горутине: иначе воркеры, пытающиеся отправить следующий
//     результат, зависли бы навсегда (если у них нет ctx.Done()). Здесь ctx
//     есть, но дренирование — страховка для чужих отправителей.
//   - Generics: Result[T] передаёт значение, ошибку и позицию одним типом.
//
// Что обычно спрашивают дальше:
//   - errgroup, fan-out/fan-in, ограничение параллелизма семафором,
//     backpressure через размер буфера.
// ============================================================================

func Generate[T any](ctx context.Context, items ...T) <-chan T {
	out := make(chan T)
	go func() {
		defer close(out)
		for _, item := range items {
			select {
			case out <- item:
			case <-ctx.Done():
				return
			}
		}
	}()
	return out
}

func Map[In, Out any](ctx context.Context, in <-chan In, workers int, fn func(In) (Out, error)) <-chan Result[Out] {
	if workers < 1 {
		workers = 1
	}
	type job struct {
		value In
		index int
	}
	jobs := make(chan job)
	go func() {
		defer close(jobs)
		index := 0
		for {
			select {
			case v, ok := <-in:
				if !ok {
					return
				}
				select {
				case jobs <- job{v, index}:
					index++
				case <-ctx.Done():
					return
				}
			case <-ctx.Done():
				return
			}
		}
	}()

	out := make(chan Result[Out])
	var wg sync.WaitGroup
	for i := 0; i < workers; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for j := range jobs {
				value, err := fn(j.value)
				select {
				case out <- Result[Out]{Value: value, Err: err, Index: j.index}:
				case <-ctx.Done():
					return
				}
			}
		}()
	}
	go func() {
		wg.Wait()
		close(out)
	}()
	return out
}

func Ordered[T any](ctx context.Context, in <-chan Result[T]) <-chan Result[T] {
	out := make(chan Result[T])
	go func() {
		defer close(out)
		pending := make(map[int]Result[T])
		next := 0
		send := func(r Result[T]) bool {
			select {
			case out <- r:
				return true
			case <-ctx.Done():
				return false
			}
		}
		for {
			select {
			case r, ok := <-in:
				if !ok {
					indexes := make([]int, 0, len(pending))
					for i := range pending {
						indexes = append(indexes, i)
					}
					sort.Ints(indexes)
					for _, i := range indexes {
						if !send(pending[i]) {
							return
						}
					}
					return
				}
				pending[r.Index] = r
				for {
					ready, found := pending[next]
					if !found {
						break
					}
					delete(pending, next)
					next++
					if !send(ready) {
						return
					}
				}
			case <-ctx.Done():
				return
			}
		}
	}()
	return out
}

func Collect[T any](ctx context.Context, in <-chan Result[T]) ([]T, error) {
	var values []T
	for {
		select {
		case r, ok := <-in:
			if !ok {
				return values, nil
			}
			if r.Err != nil {
				go func() {
					for range in {
					}
				}()
				return values, r.Err
			}
			values = append(values, r.Value)
		case <-ctx.Done():
			return values, ctx.Err()
		}
	}
}
