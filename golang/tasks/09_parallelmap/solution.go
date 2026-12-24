//go:build solution

package parallelmap

import (
	"context"
	"errors"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 9. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - При миллионе элементов горутина на элемент допустима (она дешёвая), если
//     их число ограничено семафором; запуск ограничен именно ожиданием места.
//   - Нужны ли результаты успешных вызовов, если один упал? Здесь нет.
//
// Разбор.
//   - Семафор — буферизованный канал: отправка занимает место, чтение
//     освобождает. Ожидание места идёт через select с ctx.Done(), чтобы после
//     ошибки или отмены не ждать впустую и не запускать новое.
//   - Первая ошибка сохраняется через sync.Once. Остальные вызовы получат
//     отменённый контекст и, скорее всего, вернут context.Canceled — эти
//     вторичные ошибки игнорируются, иначе пользователь увидел бы
//     «context canceled» вместо настоящей причины.
//   - Перед ожиданием места проверяем ctx.Err(): если готовы обе ветки select
//     (есть место и контекст отменён), Go выбирает случайную, и вызовы
//     запускались бы после отмены.
//   - results[i] пишут разные горутины в разные ячейки: гонки нет. Чтение
//     после wg.Wait() безопасно (Wait создаёт отношение «happens-before»).
//   - Ждём всех до возврата: иначе горутины продолжали бы писать в results
//     и использовать ресурсы вызывающего после того, как он получил ошибку.
//   - recover ставим внутри горутины: паника в другой горутине не ловится
//     recover'ом вызывающего и роняет всю программу.
//
// Что обычно спрашивают дальше:
//   - Как добавить повтор с backoff для отдельных элементов?
//   - Как ограничить общую скорость (rate limit), а не параллелизм?
// ============================================================================

func Map[T, R any](ctx context.Context, items []T, workers int, fn func(context.Context, T) (R, error)) ([]R, error) {
	if workers < 1 {
		return nil, errors.New("parallelmap: workers must be >= 1")
	}
	if len(items) == 0 {
		return []R{}, nil
	}

	parent := ctx
	ctx, cancel := context.WithCancel(ctx)
	defer cancel()

	results := make([]R, len(items))
	sem := make(chan struct{}, workers)
	var (
		wg       sync.WaitGroup
		once     sync.Once
		firstErr error
	)
	fail := func(err error) {
		once.Do(func() {
			firstErr = err
			cancel()
		})
	}

launch:
	for i, item := range items {
		if ctx.Err() != nil {
			break launch // select выбрал бы случайную готовую ветку
		}
		select {
		case sem <- struct{}{}:
		case <-ctx.Done():
			break launch
		}

		wg.Add(1)
		go func() {
			defer wg.Done()
			defer func() { <-sem }()
			defer func() {
				if v := recover(); v != nil {
					fail(&PanicError{Value: v})
				}
			}()

			r, err := fn(ctx, item)
			if err != nil {
				fail(err)
				return
			}
			results[i] = r
		}()
	}
	wg.Wait()

	if firstErr != nil {
		return nil, firstErr
	}
	if err := parent.Err(); err != nil {
		return nil, err
	}
	return results, nil
}
