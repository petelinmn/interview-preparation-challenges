//go:build solution

package fanin

import (
	"context"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 10. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Небольшая буферизация сглаживает рывки, но не заменяет отмену:
//     рано или поздно буфер заполнится.
//   - Ошибки внутри стадий: обычно канал структур {Value, Err} или errgroup.
//
// Разбор.
//   - Канал закрывает отправитель, и только он. Получатель закрыть канал не
//     может безопасно: отправка в закрытый канал вызывает панику.
//   - Утечка горутины = отправка или чтение без выхода. Поэтому КАЖДАЯ
//     блокирующая операция (отправка в out, чтение из in) идёт через select с
//     ctx.Done(). Тогда отмена гарантированно освобождает горутину.
//   - Чтение из входа Merge тоже защищено ctx: если источник завис и не
//     закрылся, без этого стадия висела бы вечно.
//   - Merge: по горутине на вход, чтобы медленный вход не блокировал быстрые.
//     Закрыть out можно только когда все горутины закончили, поэтому
//     отдельная горутина ждёт WaitGroup и закрывает канал.
//   - Для тестов без утечек удобен testing/synctest: он падает, если после
//     теста остались заблокированные горутины.
//
// Что обычно спрашивают дальше:
//   - Fan-out: раздать один канал нескольким воркерам.
//   - Как добавить ограничение скорости или приоритеты между входами?
// ============================================================================

func Generate(ctx context.Context, values ...int) <-chan int {
	out := make(chan int)
	go func() {
		defer close(out)
		for _, v := range values {
			select {
			case out <- v:
			case <-ctx.Done():
				return
			}
		}
	}()
	return out
}

func Square(ctx context.Context, in <-chan int) <-chan int {
	out := make(chan int)
	go func() {
		defer close(out)
		for {
			select {
			case v, ok := <-in:
				if !ok {
					return
				}
				select {
				case out <- v * v:
				case <-ctx.Done():
					return
				}
			case <-ctx.Done():
				return
			}
		}
	}()
	return out
}

func Merge(ctx context.Context, chans ...<-chan int) <-chan int {
	out := make(chan int)
	var wg sync.WaitGroup
	for _, in := range chans {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for {
				select {
				case v, ok := <-in:
					if !ok {
						return
					}
					select {
					case out <- v:
					case <-ctx.Done():
						return
					}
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
