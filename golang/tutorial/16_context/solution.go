//go:build solution

package ctxlesson

import (
	"context"
	"time"
)

// Разбор. Проверка ctx.Err() до select обязательна: при d == 0 и уже
// отменённом контексте обе ветки select готовы, а Go выбирает случайную.
func SleepCtx(ctx context.Context, d time.Duration) error {
	if err := ctx.Err(); err != nil {
		return err
	}
	timer := time.NewTimer(d)
	defer timer.Stop()
	select {
	case <-timer.C:
		return nil
	case <-ctx.Done():
		return ctx.Err()
	}
}

func SumUntil(ctx context.Context, in <-chan int) (int, error) {
	sum := 0
	for {
		select {
		case v, ok := <-in:
			if !ok {
				return sum, nil
			}
			sum += v
		case <-ctx.Done():
			return sum, ctx.Err()
		}
	}
}

// Разбор. defer cancel() освобождает таймер контекста сразу после возврата
// из функции, а не когда сработает таймаут.
func CallWithTimeout(d time.Duration, f func(ctx context.Context) (string, error)) (string, error) {
	ctx, cancel := context.WithTimeout(context.Background(), d)
	defer cancel()
	return f(ctx)
}

// userKey — собственный тип ключа: значение другого пакета (или строка
// "user") никогда не совпадёт с ним.
type userKey struct{}

func WithUser(ctx context.Context, id string) context.Context {
	return context.WithValue(ctx, userKey{}, id)
}

func UserFrom(ctx context.Context) (string, bool) {
	id, ok := ctx.Value(userKey{}).(string)
	return id, ok
}
